# 📋 PASSO 5: Criar Interface ITokenService (Geração e Validação de JWT)

## 🎯 Objetivo

Criar uma interface que define as operações de:
- ✅ Geração de JWT (Access Token)
- ✅ Geração de Refresh Token aleatório
- ✅ Validação de Refresh Token
- ✅ Revogação de Refresh Token (logout)

---

## 📂 Arquivo a Criar

```
src/
└── NexusEcommerce.Usuario.Application/
    └── Interfaces/
        └── ITokenService.cs  ✅ CRIAR
```

---

## 📚 Conceito: Por que uma Interface?

Usar interfaces permite:

✅ **Desacoplamento**: Controllers não sabem como JWT é gerado  
✅ **Testabilidade**: Fácil mockar para testes unitários  
✅ **Flexibilidade**: Trocar implementação sem alterar quem chama  
✅ **Contrato claro**: Define exatamente o que o serviço deve fazer  

### Exemplo de Desacoplamento:

```csharp
// ❌ SEM interface (acoplado)
public class LoginService
{
    private TokenServiceImpl _tokenService;  // ❌ Acoplado à implementação
    
    public async Task<LoginResponseDto> LoginAsync(string email, string senha)
    {
        // Usar _tokenService
    }
}

// ✅ COM interface (desacoplado)
public class LoginService
{
    private readonly ITokenService _tokenService;  // ✅ Depende de abstração
    
    public LoginService(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }
    
    public async Task<LoginResponseDto> LoginAsync(string email, string senha)
    {
        // Usar _tokenService
    }
}

// Em testes:
var mockTokenService = new Mock<ITokenService>();
var service = new LoginService(mockTokenService.Object);  // ✅ Fácil mockar!
```

---

## 🔍 Métodos da Interface ITokenService

### 1. GerarAccessToken()

```csharp
string GerarAccessToken(string identityId, string email, UserRole role);
```

**O que faz:**
- Gera um JWT (JSON Web Token) criptografado
- Token contém as informações do usuário (identityId, email, role)
- Token é assinado com a chave secreta
- Token expira em 60 minutos

**Parâmetros:**
- `identityId` - ID do usuário no ASP.NET Core Identity
- `email` - Email do usuário
- `role` - Papel do usuário (Cliente, Moderador, Admin)

**Retorno:**
- String contendo o JWT

**Exemplo:**
```csharp
var token = _tokenService.GerarAccessToken(
    identityId: "user-123",
    email: "joao@example.com",
    role: UserRole.Moderador
);

// Resultado: 
// "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJ1c2VyLTEyMyIsImVtYWlsIjoiam9hb0BleGFtcGxlLmNvbSIsInJvbGUiOiJNb2Rlcm...
```

**Como funciona:**
1. Prepara os dados (claims) do token
2. Assina com a chave secreta
3. Adiciona expiração (60 minutos)
4. Encoda em base64
5. Retorna string do JWT

---

### 2. GerarRefreshToken()

```csharp
string GerarRefreshToken();
```

**O que faz:**
- Gera um token aleatório seguro
- Usa RandomNumberGenerator (criptografia forte)
- Retorna em Base64

**Parâmetros:**
- Nenhum

**Retorno:**
- String contendo o refresh token aleatório

**Exemplo:**
```csharp
var refreshToken = _tokenService.GerarRefreshToken();

// Resultado (exemplo):
// "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8BnOpQrStUvWxYz="
```

**Como funciona:**
1. Cria array de 32 bytes aleatórios
2. Converte para Base64
3. Retorna a string

**Por que 32 bytes?**
- 256 bits de entropia
- Padrão de segurança internacional
- Computacionalmente impossível adivinhar

---

### 3. ValidarRefreshTokenAsync()

```csharp
Task<bool> ValidarRefreshTokenAsync(string token, string identityId);
```

**O que faz:**
- Valida se um refresh token é válido
- Verifica se existe no banco
- Verifica se não foi revogado
- Verifica se não expirou

**Parâmetros:**
- `token` - O refresh token a validar
- `identityId` - ID do usuário (para garantir que é dele)

**Retorno:**
- `true` se válido
- `false` se inválido/revogado/expirado

**Exemplo:**
```csharp
var valido = await _tokenService.ValidarRefreshTokenAsync(
    token: "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
    identityId: "user-123"
);

if (!valido)
{
    // Token expirou, foi revogado, ou não existe
    throw new Exception("Token inválido");
}
```

**Validações realizadas:**
```sql
WHERE Token = @token
  AND IdentityUserId = @identityId
  AND Revogado = false
  AND ExpiraEm > GETUTCDATE()
```

---

### 4. RevogarRefreshTokenAsync()

```csharp
Task RevogarRefreshTokenAsync(string token, string identityId);
```

**O que faz:**
- Marca um refresh token como revogado
- Usado em logout
- Usado ao renovar token (revoga o antigo, cria novo)

**Parâmetros:**
- `token` - O refresh token a revogar
- `identityId` - ID do usuário

**Retorno:**
- Task (void assincronamente)

**Exemplo:**
```csharp
await _tokenService.RevogarRefreshTokenAsync(
    token: "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
    identityId: "user-123"
);

// Agora o token é inútil (marcado como revogado)
```

**O que muda no banco:**
```sql
UPDATE RefreshTokens
SET Revogado = true,
    RevogadoEm = GETUTCDATE()
WHERE Token = @token
  AND IdentityUserId = @identityId
```

---

## 💡 Fluxo Completo de Uso

### Login:
```
1. Usuário envia email + senha
2. LoginService valida com UserManager
3. TokenService.GerarAccessToken() → JWT
4. TokenService.GerarRefreshToken() → Token aleatório
5. Salva refresh token no banco
6. Retorna ambos para o cliente
```

### Requisição com Token:
```
1. Cliente envia: Authorization: Bearer <JWT>
2. Middleware valida JWT (sem consultar banco)
3. Se válido, processa requisição
4. Se inválido/expirado, retorna 401
```

### Refresh Token:
```
1. Cliente recebe 401 (access token expirou)
2. Cliente envia refresh token para /api/auth/refresh-token
3. TokenService.ValidarRefreshTokenAsync() → valida no banco
4. Se OK:
   - TokenService.GerarAccessToken() → novo JWT
   - TokenService.RevogarRefreshTokenAsync() → revoga antigo
   - TokenService.GerarRefreshToken() → novo refresh
   - Salva novo refresh no banco
   - Retorna novos tokens
```

### Logout:
```
1. Cliente envia refresh token para /api/auth/logout
2. TokenService.RevogarRefreshTokenAsync() → marca como revogado
3. Não importa se JWT ainda é válido, refresh está inútil
4. Próximas tentativas de usar refresh falham
```

---

## ✅ Resultado Esperado

Após este passo, teremos uma interface clara que define:
- Como gerar tokens (1 método)
- Como gerar refresh (1 método)
- Como validar refresh (1 método)
- Como revogar refresh (1 método)

```csharp
public interface ITokenService
{
    string GerarAccessToken(string identityId, string email, UserRole role);
    string GerarRefreshToken();
    Task<bool> ValidarRefreshTokenAsync(string token, string identityId);
    Task RevogarRefreshTokenAsync(string token, string identityId);
}
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `ITokenService.cs` criado no caminho correto
- ✅ 4 métodos definidos
- ✅ Comentários explicando cada método
- ✅ Compila sem erros
- ✅ Interface bem documentada

---

## 🔗 Próximos Passos

Após este passo, iremos para:

**PASSO 6: Criar Interface IAutenticacaoService** - Interface para login, logout, refresh e listar usuários

