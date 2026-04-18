# PASSO 08: Implementar TokenService

## 📋 Objetivo

Implementar a classe `TokenService` que implementa a interface `ITokenService`, responsável por:
- Gerar JWT (JSON Web Tokens) com 60 minutos de expiração
- Gerar Refresh Tokens aleatórios e seguros
- Validar Refresh Tokens no banco de dados
- Revogar Refresh Tokens (logout e token rotation)

## 🎯 O que será realizado?

Criar `src/NexusEcommerce.Usuario.Infrastructure/Services/TokenService.cs` com:

### 1. **Geração de Access Token (JWT)**
```csharp
public string GerarAccessToken(string identityId, string email, UserRole role)
```
- Cria JWT assinado com HMACSHA256
- TTL: 60 minutos
- Claims: sub (identityId), email, role, iat, exp, iss, aud
- Retorna string em Base64URL format

### 2. **Geração de Refresh Token**
```csharp
public string GerarRefreshToken()
```
- Cria 32 bytes aleatórios com `RandomNumberGenerator.Create()`
- Converte para Base64
- Cada chamada gera novo token único
- Armazenado no banco pelo AutenticacaoService

### 3. **Validação de Refresh Token**
```csharp
public async Task<bool> ValidarRefreshTokenAsync(string token, string identityId)
```
- Consulta banco por token + identityId
- Verifica: não foi revogado, não expirou
- Retorna true/false (sem exceção)

### 4. **Revogação de Refresh Token**
```csharp
public async Task RevogarRefreshTokenAsync(string token, string identityId)
```
- Marca refresh token como revogado no banco
- Define RevogadoEm = DateTime.UtcNow
- Usado em logout e token rotation

## 🔧 Dependências e Configurações

### Bibliotecas Necessárias
```csharp
using System.IdentityModel.Tokens.Jwt;  // JWT operations
using Microsoft.IdentityModel.Tokens;   // Token validation/creation
using System.Security.Cryptography;     // RandomNumberGenerator
```

### Configuração da Chave Secreta

A chave secreta precisa ser:
- **Mínimo 32 caracteres** (256 bits) para HMACSHA256
- **Armazenada em Secret Manager** ou variável de ambiente
- **Nunca em código-fonte**
- **Mesmo em todos os servidores** (para validação consistente)

Exemplo de configuração:
```json
{
  "JwtSettings": {
    "SecretKey": "sua-chave-secreta-super-segura-min-32-caracteres",
    "ExpiracaoEmMinutos": 60,
    "Issuer": "NexusEcommerce",
    "Audience": "NexusEcommerceUsers"
  }
}
```

### Constructor Injection
```csharp
public class TokenService(
    ApplicationDbContext context,
    IConfiguration configuration) : ITokenService
{
    private readonly string _secretKey = configuration["JwtSettings:SecretKey"];
    private readonly int _expiracaoEmMinutos = int.Parse(
        configuration["JwtSettings:ExpiracaoEmMinutos"] ?? "60");
    // ...
}
```

## 🔐 Segurança - JWT

### Estrutura do JWT
```
header.payload.signature
```

### Header
```json
{
  "alg": "HS256",      // Algorithm: HMAC SHA256
  "typ": "JWT"         // Type: JSON Web Token
}
```

### Payload (Claims)
```json
{
  "sub": "user-123",                    // Subject (NameIdentifier)
  "email": "joao@example.com",          // Email
  "role": "Moderador",                  // Role name
  "role_value": "1",                    // Role numeric value
  "iat": 1681379445,                    // Issued At (Unix timestamp)
  "exp": 1681383045,                    // Expiration (Unix timestamp)
  "iss": "NexusEcommerce",              // Issuer
  "aud": "NexusEcommerceUsers"          // Audience
}
```

### Signature
```
HMACSHA256(
  base64UrlEncode(header) + "." + base64UrlEncode(payload),
  "sua-chave-secreta"
)
```

## 🔐 Segurança - Refresh Token Rotation

### Token Rotation Pattern
```
1. Login: emite RT1 + AT1
2. AT1 expira (60 min)
3. Cliente envia RT1 para renovar
4. Servidor:
   - Valida RT1 (existe, não revogado, não expirou)
   - REVOGA RT1 (marca como revogado)
   - Emite RT2 (novo) + AT2 (novo)
5. Cliente usa RT2 para próxima renovação
6. RT1 não funciona mais (foi revogado)
```

Benefícios:
- Se RT1 for roubado, é revogado após usar uma vez
- Cada refresh cria novo token
- Logout revoga imediatamente
- Pode detectar token reuse attack

## 📊 Fluxo de Autenticação com TokenService

```
┌─────────────────┐
│ 1. User Login   │  email + password
└────────┬────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 2. AutenticacaoService.LoginAsync()     │
│    - Valida credenciais no Identity     │
│    - Busca cliente no banco             │
└────────┬────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 3. TokenService.GerarAccessToken()      │  ← PASSO 08
│    - Cria JWT com identityId, email,    │
│      role, exp=60min                    │
│    - Retorna string Base64URL           │
└────────┬────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 4. TokenService.GerarRefreshToken()     │  ← PASSO 08
│    - Cria 32 bytes aleatórios           │
│    - Converte para Base64               │
│    - Retorna string                     │
└────────┬────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 5. AutenticacaoService.LoginAsync()     │
│    - Salva RefreshToken no banco        │
│    - Retorna LoginResponseDto           │
│      { AccessToken, RefreshToken }      │
└────────┬────────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ 6. Cliente armazena tokens              │
│    - localStorage ou memory              │
└─────────────────────────────────────────┘
```

## 🧪 Testes Esperados (Futuro)

- Gerar Access Token com claims corretos
- Access Token contém role como string e número
- Access Token expira em 60 minutos
- Gerar Refresh Token cria novo cada vez
- Validar Refresh Token válido retorna true
- Validar Refresh Token revogado retorna false
- Validar Refresh Token expirado retorna false
- Validar Refresh Token de outro usuário retorna false
- Revogar Refresh Token marca como revogado
- Revogar duas vezes não falha (idempotência)

## ✅ Checklist de Implementação

- [ ] Criar arquivo TokenService.cs em Infrastructure/Services/
- [ ] Constructor com injeção de ApplicationDbContext e IConfiguration
- [ ] Implementar GerarAccessToken(string identityId, string email, UserRole role)
  - [ ] Criar SecurityKey com chave secreta
  - [ ] Criar SigningCredentials (HMACSHA256)
  - [ ] Criar JwtSecurityTokenHandler
  - [ ] Adicionar claims (sub, email, role, iat, exp, iss, aud)
  - [ ] Criar JwtSecurityToken
  - [ ] Retornar token como string
- [ ] Implementar GerarRefreshToken()
  - [ ] Criar array de 32 bytes
  - [ ] Usar RandomNumberGenerator.Create()
  - [ ] Converter para Base64
  - [ ] Retornar string
- [ ] Implementar ValidarRefreshTokenAsync(string token, string identityId)
  - [ ] Query FirstOrDefaultAsync filtrando token + identityId
  - [ ] Verificar se não foi revogado
  - [ ] Verificar se não expirou
  - [ ] Retornar true/false
- [ ] Implementar RevogarRefreshTokenAsync(string token, string identityId)
  - [ ] Query FirstOrDefaultAsync filtrando token + identityId
  - [ ] Marcar como revogado
  - [ ] Setar RevogadoEm = DateTime.UtcNow
  - [ ] SaveChangesAsync()
- [ ] Adicionar comentários linha a linha em português
- [ ] Executar run_build() para verificar compilação
- [ ] Prosseguir para PASSO 09

## 🔄 Sequência de Implementação

```
PASSO 07 ✅ (IClienteService Helpers)
    ↓
PASSO 08 🔄 (TokenService Implementation) ← AGORA
    ↓
PASSO 09 (AutenticacaoService Implementation)
    ↓
PASSO 10+ (DbContext, EF Configuration, Controller, etc)
```

## 📚 Referências Técnicas

- [JWT (RFC 7519)](https://tools.ietf.org/html/rfc7519)
- [System.IdentityModel.Tokens.Jwt](https://docs.microsoft.com/en-us/dotnet/api/system.identitymodel.tokens.jwt)
- [Microsoft.IdentityModel.Tokens](https://docs.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.tokens)
- [ASP.NET Core JWT Bearer](https://docs.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn)

---

**Status**: Pronto para implementação  
**Bloqueadores**: Nenhum  
**Próximo Passo**: Criar arquivo TokenService.cs e implementar 4 métodos
