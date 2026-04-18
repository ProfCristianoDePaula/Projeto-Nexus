# 📋 PASSO 2: Criar Entity RefreshToken (Armazenar Tokens no Banco)

## 🎯 Objetivo

Criar uma **entidade que armazena Refresh Tokens no banco de dados**. Isso permite:
- ✅ **Logout real**: Revogar tokens quando o usuário faz logout
- ✅ **Auditoria**: Rastrear quem fez login e de onde
- ✅ **Segurança**: Controlar múltiplas sessões simultâneas
- ✅ **Invalidação**: Forçar novo login em caso de suspeita de segurança

---

## 📂 Arquivo a Criar

```
src/
└── NexusEcommerce.Usuario.Infrastructure/
    └── Entities/
        └── RefreshToken.cs  ✅ CRIAR
```

---

## 📚 Conceito: Por que Armazenar Refresh Token no Banco?

### ❌ FORMA INSEGURA (apenas TTL):
```
JWT com TTL de 7 dias
↓
Usuário faz logout, mas o JWT ainda é válido por 7 dias
↓
Se alguém conseguir o token, pode usar por toda semana
↓
PROBLEMA: Logout não funciona realmente!
```

### ✅ FORMA SEGURA (com banco de dados):
```
JWT com TTL de 60 minutos (curto)
Refresh Token armazenado no banco com TTL de 7 dias
↓
Usuário faz logout → marca Refresh Token como revogado
↓
Se alguém conseguir o token antigo, não consegue renovar
↓
RESULTADO: Logout real e imediato!
```

---

## 🔍 Propriedades da Entity RefreshToken

| Propriedade | Tipo | Descrição | Importante |
|---|---|---|---|
| `Id` | `Guid` | Identificador único do refresh token | PK (Primary Key) |
| `IdentityUserId` | `string` | ID do usuário no Identity (FK) | Vincula ao usuário |
| `Token` | `string` | Token criptografado/hash | Nunca armazenar em claro |
| `CriadoEm` | `DateTime` | Quando o token foi gerado | Auditoria |
| `ExpiraEm` | `DateTime` | Quando o token expira | Validação automática |
| `Revogado` | `bool` | Se foi invalidado (logout) | Segurança |
| `RevogadoEm` | `DateTime?` | Quando foi revogado | Auditoria |
| `IpOrigem` | `string?` | IP de origem da requisição | Segurança |
| `UserAgent` | `string?` | Navegador/cliente que fez login | Segurança |

---

## 💡 Fluxo de Uso do RefreshToken

### Cenário 1: Login Bem-Sucedido
```
1. Usuário faz login com email + senha
2. Sistema valida credentials no Identity
3. Gera Access Token (JWT, 60 min)
4. Gera Refresh Token (aleatório, 7 dias)
5. Salva Refresh Token no banco com:
   - IdentityUserId
   - Token
   - ExpiraEm
   - IpOrigem (para auditoria)
   - UserAgent (para auditoria)
6. Retorna access + refresh para o cliente
```

### Cenário 2: Access Token Expirou
```
1. Cliente faz requisição com access token expirado
2. Sistema retorna erro 401 Unauthorized
3. Cliente envia refresh token para /auth/refresh-token
4. Sistema busca refresh token no banco
5. Valida:
   - Refresh token existe?
   - Não está revogado?
   - Não está expirado?
6. Se OK: gera novo access token
7. Se OK: revoga refresh token antigo
8. Se OK: cria novo refresh token
9. Retorna novo par de tokens
```

### Cenário 3: Logout
```
1. Usuário faz logout
2. Envia refresh token para /auth/logout
3. Sistema busca refresh token no banco
4. Marca como:
   - Revogado = true
   - RevogadoEm = DateTime.UtcNow
5. Salva alteração
6. Token agora é inútil (mesmo que não esteja expirado)
```

---

## ✅ Resultado Esperado

Após este passo:

```csharp
// Exemplo de criação
var refreshToken = new RefreshToken
{
    Id = Guid.NewGuid(),
    IdentityUserId = "user-123",
    Token = "aleatório-base64-muito-longo",
    CriadoEm = DateTime.UtcNow,
    ExpiraEm = DateTime.UtcNow.AddDays(7),
    Revogado = false,
    IpOrigem = "192.168.1.100",
    UserAgent = "Mozilla/5.0..."
};

// Depois, no logout:
refreshToken.Revogado = true;
refreshToken.RevogadoEm = DateTime.UtcNow;
// Salvar no banco
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `RefreshToken.cs` criado no caminho correto
- ✅ 9 propriedades implementadas corretamente
- ✅ Tipos de dados apropriados
- ✅ Código bem comentado
- ✅ Compila sem erros

---

## 🔗 Próximos Passos

Após este passo, iremos para o **PASSO 3: Modificar Entidade Cliente para Incluir Roles**.

Isso permitirá que cada usuário tenha um role (Cliente, Moderador ou Administrador).
