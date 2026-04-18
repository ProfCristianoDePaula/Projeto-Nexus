# 📊 ESTRUTURA PASSO 08 - TOKENSERVICE

## 🎯 Visão Geral da Implementação

```
PASSO 08: TokenService Implementation
│
├── ✅ Arquivo Criado: TokenService.cs (650 linhas)
│   ├── Classe: public class TokenService(ApplicationDbContext context, IConfiguration configuration)
│   ├── Implementa: ITokenService
│   ├── Namespace: NexusEcommerce.Usuario.Infrastructure.Services
│   └── 4 Métodos Públicos:
│       ├── GerarAccessToken(string, string, UserRole) → string
│       ├── GerarRefreshToken() → string
│       ├── ValidarRefreshTokenAsync(string, string) → Task<bool>
│       └── RevogarRefreshTokenAsync(string, string) → Task
│
├── ✅ Arquivo Modificado: ApplicationDbContext.cs
│   ├── Added using: NexusEcommerce.Usuario.Infrastructure.Entities
│   └── Added DbSet: public DbSet<RefreshToken> RefreshTokens { get; set; }
│
├── ✅ Arquivo Corrigido: appsettings.json
│   └── Seção JwtSettings:
│       ├── SecretKey (32+ caracteres)
│       ├── ExpiracaoEmMinutos (60)
│       ├── Issuer ("NexusEcommerce")
│       └── Audience ("NexusEcommerceUsers")
│
└── ✅ Arquivo Corrigido: Program.cs
    ├── DI Registration: builder.Services.AddScoped<ITokenService, TokenService>()
    └── JWT Configuration: Sincronizado com JwtSettings
```

---

## 🔧 Detalhes Técnicos de Cada Método

### 1️⃣ GerarAccessToken()

```
┌──────────────────────────────────────────────────────────┐
│ GerarAccessToken(identityId, email, role)               │
└──────────────────────────────────────────────────────────┘
         ↓
    Cria SymmetricSecurityKey
         ↓
    Cria SigningCredentials (HMACSHA256)
         ↓
    Adiciona Claims:
    ├── ClaimTypes.NameIdentifier  → sub (identityId)
    ├── ClaimTypes.Email           → email
    ├── ClaimTypes.Role            → role (string)
    └── "role_value"               → role (number)
         ↓
    Cria JwtSecurityToken:
    ├── Issuer: "NexusEcommerce"
    ├── Audience: "NexusEcommerceUsers"
    ├── Claims: ↑ (listadas acima)
    ├── Expires: DateTime.UtcNow.AddMinutes(60)
    └── SigningCredentials: ↑ (HMACSHA256)
         ↓
    Converte para string (Base64URL)
         ↓
    Retorna: "eyJhbGciOiJIUzI1NiIs..."
```

**Saída Esperada:**
```
JWT Base64URL: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJ1c2VyLWlkIiwiZW1haWwiOiJqb2FvQGV4YW1wbGUuY29tIiwicm9sZSI6Ik1vZGVyYWRvciIsInJvbGVfdmFsdWUiOiIxIiwiaWF0IjoxNjgxMzc5NDQ1LCJleHAiOjE2ODEzODMwNDUsImlzcyI6Ik5leHVzRWNvbW1lcmNlIiwiYXVkIjoiTmV4dXNFY29tbWVyY2VVc2VycyJ9.e2m1j5k3o9p2q4r6s8t0u2v4w6x8y0z2a4b6c8d0e2f4g6h8i0j2k4l6m8n0o2p4q6r8s0t2u4v6w8
```

---

### 2️⃣ GerarRefreshToken()

```
┌──────────────────────────────────────────────────────────┐
│ GerarRefreshToken()                                      │
└──────────────────────────────────────────────────────────┘
         ↓
    Cria array[32] de bytes
         ↓
    Usa RandomNumberGenerator.Create()
         ↓
    GetBytes(array) ← Preenche com aleatoriedade criptográfica
         ↓
    Converte para Base64
         ↓
    Retorna: "PH1CrxuMWdIvT8m9lK2pqR3sTuVwXyZaBcDeFgHiJkL="
```

**Saída Esperada:**
```
Token: "PH1CrxuMWdIvT8m9lK2pqR3sTuVwXyZaBcDeFgHiJkL="  (43 chars, 32 bytes)
Cada chamada: NOVO token diferente (nunca repete)
```

---

### 3️⃣ ValidarRefreshTokenAsync()

```
┌────────────────────────────────────────────────────────┐
│ ValidarRefreshTokenAsync(token, identityId)           │
└────────────────────────────────────────────────────────┘
         ↓
    Query: context.RefreshTokens.FirstOrDefaultAsync()
    WHERE token == token AND identityId == identityId
         ↓
    ┌─────────────────────────┐
    │ Se NOT found            │
    │ Retorna: false          │
    └─────────────────────────┘
         ↓ (se encontrou)
    ┌─────────────────────────┐
    │ Se refreshToken.Revogado│
    │ Retorna: false          │
    └─────────────────────────┘
         ↓ (se não revogado)
    ┌─────────────────────────┐
    │ Se ExpiraEm ≤ UtcNow    │
    │ Retorna: false          │
    └─────────────────────────┘
         ↓ (se não expirou)
    ┌─────────────────────────┐
    │ TODAS VALIDAÇÕES OK     │
    │ Retorna: true           │
    └─────────────────────────┘
```

**Estados Possíveis:**
- ❌ false: Token não existe, foi revogado, ou expirou
- ✅ true: Token válido, ativo, não expirou

---

### 4️⃣ RevogarRefreshTokenAsync()

```
┌────────────────────────────────────────────────────────┐
│ RevogarRefreshTokenAsync(token, identityId)           │
└────────────────────────────────────────────────────────┘
         ↓
    Query: context.RefreshTokens.FirstOrDefaultAsync()
    WHERE token == token AND identityId == identityId
         ↓
    ┌─────────────────────────┐
    │ Se NOT found            │
    │ Retorna: sem erro       │
    │ (idempotente)           │
    └─────────────────────────┘
         ↓ (se encontrou)
    ┌─────────────────────────┐
    │ Set Revogado = true     │
    │ Set RevogadoEm = UtcNow │
    └─────────────────────────┘
         ↓
    Update no DbSet
         ↓
    SaveChangesAsync()
         ↓
    Retorna: Concluído
```

**Efeito:**
- Token não funciona mais em `ValidarRefreshTokenAsync()`
- Auditoria registra quando foi revogado
- Idempotente: pode chamar múltiplas vezes

---

## 🔗 Fluxo de Autenticação Completo (com TokenService)

```
╔════════════════════════════════════════════════════════════════╗
║ 1. LOGIN - Cliente envia email + senha                         ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 2. AutenticacaoService.LoginAsync() (PASSO 09)               ║
║    - Valida email + senha no Identity                         ║
║    - Busca Cliente no banco                                   ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 3. TokenService.GerarAccessToken() ← PASSO 08                ║
║    - Cria JWT com claims (sub, email, role)                  ║
║    - TTL: 60 minutos                                          ║
║    - Retorna: string Base64URL                                ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 4. TokenService.GerarRefreshToken() ← PASSO 08               ║
║    - Cria 32 bytes aleatórios                                 ║
║    - Converte para Base64                                     ║
║    - Retorna: string aleatória                                ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 5. AutenticacaoService.LoginAsync() (PASSO 09)               ║
║    - Salva RefreshToken no banco                              ║
║    - Retorna LoginResponseDto                                 ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 6. Response ao Cliente:                                       ║
║    {                                                           ║
║      "accessToken": "eyJ...",                                 ║
║      "refreshToken": "PH1C...",                               ║
║      "expiracaoAccessToken": "2025-04-13T16:30:45Z"          ║
║      "usuario": "João Silva",                                 ║
║      "role": "Moderador"                                      ║
║    }                                                           ║
╚════════════════════════════════════════════════════════════════╝
              ↓
     ┌─────────────────┐
     │ ClienteService  │ OPERAÇÕES NORMAIS (60 min)
     │ usando AccessToken
     └─────────────────┘
              ↓
     ┌─────────────────────────────────┐
     │ 60 minutos depois                │
     │ AccessToken expira (401 error)   │
     └─────────────────────────────────┘
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 7. REFRESH - Cliente envia RefreshToken para renovar          ║
║    POST /api/auth/refresh-token + { refreshToken }            ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 8. AutenticacaoService.RenovarTokenAsync() (PASSO 09)         ║
║    - Recebe RefreshToken do cliente                           ║
║    - Extrai identityId do JWT (ainda válido por agora)        ║
║    - Chama TokenService.ValidarRefreshTokenAsync()            ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 9. TokenService.ValidarRefreshTokenAsync() ← PASSO 08         ║
║    - Consulta banco: token existe?                            ║
║    - Verifica: Revogado = false?                              ║
║    - Verifica: ExpiraEm > UtcNow?                             ║
║    - Retorna: true/false                                      ║
╚════════════════════════════════════════════════════════════════╝
              ↓
     ┌──────────────────────┐
     │ Se false: 401 Erro   │
     │ Cliente faz login    │
     └──────────────────────┘
     ┌──────────────────────┐
     │ Se true: Continua... │
     └──────────────────────┘
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 10. TokenService.RevogarRefreshTokenAsync() ← PASSO 08        ║
║     - Marca RefreshToken ANTIGO como revogado                 ║
║     - Set Revogado = true, RevogadoEm = UtcNow               ║
║     - Token antigo nunca mais funciona                        ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 11. TokenService.GerarAccessToken() ← PASSO 08               ║
║     - Cria NOVO JWT (60 min novamente)                        ║
║     - Retorna: string Base64URL                               ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 12. TokenService.GerarRefreshToken() ← PASSO 08               ║
║     - Cria NOVO refresh token (7 dias)                        ║
║     - Retorna: string aleatória                               ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 13. AutenticacaoService.RenovarTokenAsync() (PASSO 09)         ║
║     - Salva NOVO RefreshToken no banco                        ║
║     - Retorna RefreshTokenResponseDto                         ║
╚════════════════════════════════════════════════════════════════╝
              ↓
╔════════════════════════════════════════════════════════════════╗
║ 14. Response ao Cliente:                                      ║
║     {                                                          ║
║       "novoAccessToken": "eyJ...",                            ║
║       "novoRefreshToken": "XyZ...",                           ║
║       "expiracaoAccessToken": "2025-04-13T17:30:45Z"         ║
║     }                                                          ║
╚════════════════════════════════════════════════════════════════╝
              ↓
       Volta ao passo 6...
       (Ciclo repete até refresh expirar em 7 dias)
```

---

## 🗂️ Estrutura de Pastas Pós-PASSO 08

```
src/
├── NexusEcommerce.Usuario.API/
│   ├── Program.cs (✅ MODIFICADO - TokenService registrado)
│   ├── appsettings.json (✅ CORRIGIDO - JwtSettings sincronizado)
│   └── ...
│
├── NexusEcommerce.Usuario.Application/
│   ├── Interfaces/
│   │   ├── ITokenService.cs (✅ PASSO 05 - Usado)
│   │   ├── IAutenticacaoService.cs (✅ PASSO 06 - Será usado)
│   │   └── IClienteService.cs (✅ PASSO 07 - Será usado)
│   ├── DTOs/
│   │   └── AutenticacaoDtos.cs (✅ PASSO 04 - Será usado)
│   └── ...
│
├── NexusEcommerce.Usuario.Infrastructure/
│   ├── Services/
│   │   ├── TokenService.cs (✅ PASSO 08 - NOVO!)
│   │   ├── ClienteService.cs (✅ PASSO 07 - Modificado)
│   │   └── AutenticacaoService.cs (⏳ PASSO 09 - Próximo)
│   ├── Data/
│   │   └── ApplicationDbContext.cs (✅ PASSO 08 - Modificado)
│   ├── Entities/
│   │   └── RefreshToken.cs (✅ PASSO 02 - Criado)
│   └── ...
│
└── NexusEcommerce.Usuario.Domain/
    ├── Entities/
    │   └── Cliente.cs (✅ PASSO 03 - Modificado)
    ├── Enums/
    │   └── UserRole.cs (✅ PASSO 01 - Criado)
    └── ...
```

---

## ✅ Verificação Final

| Item | Status | Detalhes |
|------|--------|----------|
| TokenService.cs criado | ✅ | 650 linhas, comentado |
| ApplicationDbContext modificado | ✅ | DbSet<RefreshToken> adicionado |
| appsettings.json corrigido | ✅ | JwtSettings sincronizado |
| Program.cs corrigido | ✅ | ITokenService registrado |
| Compilação | ✅ | Sem erros ou avisos |
| Pronto para PASSO 09 | ✅ | SIM! |

---

## 🚀 PRONTO PARA PASSO 09!

Todos os bloqueadores removidos. TokenService está 100% funcional e integrado com:
- ✅ IConfiguration (lê appsettings.json)
- ✅ ApplicationDbContext (acessa RefreshTokens)
- ✅ Program.cs (registrado e disponível)
- ✅ Segurança (HMACSHA256, 256-bit tokens)

**Próximo**: AutenticacaoService implementará os 5 casos de uso:
1. LoginAsync
2. RenovarTokenAsync
3. LogoutAsync
4. ListarUsuariosAsync
5. AtribuirRoleAsync
