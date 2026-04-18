# 🔐 PASSO 12: AuthController - 5 Endpoints de Autenticação

## 📋 Resumo

Criação do **AuthController** com 5 endpoints REST para autenticação e autorização. Este controller mapeia as operações de negócio da `IAutenticacaoService` para endpoints HTTP.

---

## 🎯 Objetivos

1. ✅ Criar classe `AuthController` em `src/NexusEcommerce.Usuario.API/Controllers/`
2. ✅ Implementar 5 endpoints HTTP
3. ✅ Mapear DTOs para requests/responses
4. ✅ Aplicar autorização com `[Authorize]` e `[AllowAnonymous]`
5. ✅ Tratar exceções e retornar status HTTP apropriados
6. ✅ Capturar IP e User-Agent para auditoria

---

## 📊 Arquitetura dos Endpoints

| Método | Rota | Função | Autorização | DTOs |
|--------|------|--------|-------------|------|
| **POST** | `/api/auth/login` | Autentica usuário | `[AllowAnonymous]` | `LoginInputModel` → `LoginResponseDto` |
| **POST** | `/api/auth/refresh-token` | Renova access token | `[Authorize]` | `RefreshTokenInputModel` → `RefreshTokenResponseDto` |
| **POST** | `/api/auth/logout` | Revoga refresh token | `[Authorize]` | `LogoutInputModel` → Task |
| **GET** | `/api/auth/usuarios` | Lista usuários paginados | `[Authorize(Roles="Administrador,Moderador")]` | Query params → `PaginacaoDto<UsuarioPaginadoDto>` |
| **POST** | `/api/auth/atribuir-role` | Atribui role a usuário | `[Authorize(Roles="Administrador")]` | `AtribuirRoleInputModel` → Task |

---

## 🔑 Pontos-Chave de Segurança

### 1. **Extração Segura de IdentityId**
```csharp
// ✅ CORRETO: Extrair do token JWT validado
var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

// ❌ ERRADO: Aceitar do JSON (front-end pode falsificar)
var identityId = model.IdentityId; // Nunca!
```

### 2. **Captura de Auditoria**
```csharp
// IP da requisição
var ipOrigem = HttpContext.Connection.RemoteIpAddress?.ToString();

// User-Agent do navegador/dispositivo
var userAgent = Request.Headers.UserAgent.ToString();
```

### 3. **Tratamento de Exceções**
- `ArgumentException` → 400 Bad Request
- `InvalidOperationException` → 400 Bad Request
- `UnauthorizedAccessException` → 401 Unauthorized
- `DomainException` → 400 Bad Request

### 4. **RBAC (Role-Based Access Control)**
- `[Authorize]` → Requer token JWT válido
- `[Authorize(Roles="Administrador")]` → Apenas admin
- `[Authorize(Roles="Administrador,Moderador")]` → Admin ou moderador
- `[AllowAnonymous]` → Sem autenticação

---

## 📝 InputModels Necessários

Os seguintes modelos de entrada serão adicionados a `InputModels.cs`:

```csharp
// ✅ Já existe em InputModels.cs
public class LoginInputModel { ... }

// ✨ NOVO - Para renovação de token
public class RefreshTokenInputModel
{
    [Required]
    public required string RefreshToken { get; set; }
}

// ✨ NOVO - Para logout
public class LogoutInputModel
{
    [Required]
    public required string RefreshToken { get; set; }
}

// ✨ NOVO - Para atribuir role
public class AtribuirRoleInputModel
{
    [Required]
    public Guid ClienteId { get; set; }

    [Required]
    public required string NovoRole { get; set; }
}
```

---

## 🚀 Implementação do AuthController

### Estrutura Geral

```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize] // Padrão: requer autenticação
public class AuthController(IAutenticacaoService autenticacaoService) : ControllerBase
{
    // 5 endpoints aqui
}
```

### Endpoint 1: Login (POST /api/auth/login)

```
POST /api/auth/login
Content-Type: application/json

{
  "email": "joao@example.com",
  "senha": "Senha123!"
}

RESPOSTA (200 OK):
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4...",
  "expiracaoAccessToken": "2025-04-13T16:45:00Z",
  "usuario": "João Silva",
  "role": "Cliente"
}

ERRO (400 Bad Request):
{
  "erro": "Email ou senha inválidos."
}
```

### Endpoint 2: Refresh Token (POST /api/auth/refresh-token)

```
POST /api/auth/refresh-token
Authorization: Bearer <access_token>
Content-Type: application/json

{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4..."
}

RESPOSTA (200 OK):
{
  "novoAccessToken": "eyJhbGciOiJIUzI1NiIs...",
  "novoRefreshToken": "a9B8c7D6e5F4g3H2i1J0...",
  "expiracaoAccessToken": "2025-04-13T17:45:00Z"
}

ERRO (401 Unauthorized):
{
  "erro": "Refresh token inválido ou expirou."
}
```

### Endpoint 3: Logout (POST /api/auth/logout)

```
POST /api/auth/logout
Authorization: Bearer <access_token>
Content-Type: application/json

{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4..."
}

RESPOSTA (200 OK):
{
  "mensagem": "Logout realizado com sucesso."
}
```

### Endpoint 4: Listar Usuários (GET /api/auth/usuarios)

```
GET /api/auth/usuarios?pagina=1&itensPorPagina=10
Authorization: Bearer <access_token>

RESPOSTA (200 OK):
{
  "itens": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "nomeCompleto": "João Silva",
      "email": "joao@example.com",
      "cpf": "123.456.789-00",
      "role": "Cliente",
      "criadoEm": "2025-04-10T10:30:00Z"
    }
  ],
  "paginaAtual": 1,
  "totalPaginas": 5,
  "totalRegistros": 50,
  "temProxima": true,
  "temAnterior": false
}
```

### Endpoint 5: Atribuir Role (POST /api/auth/atribuir-role)

```
POST /api/auth/atribuir-role
Authorization: Bearer <access_token>
Content-Type: application/json

{
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "novoRole": "Moderador"
}

RESPOSTA (200 OK):
{
  "mensagem": "Role atribuído com sucesso."
}

ERRO (403 Forbidden):
{
  "erro": "Você não tem permissão para atribuir roles."
}
```

---

## 🔄 Fluxo de Token

### 1️⃣ **Login**
```
Cliente → POST /login (email, senha)
          → Valida credenciais
          → Gera JWT (60min) + Refresh Token (7 dias)
          → Salva RefreshToken no banco
          ← Retorna ambos os tokens
```

### 2️⃣ **Token Expirado**
```
Cliente → Recebe 401 Unauthorized
          → POST /refresh-token (refreshToken)
          → Valida refreshToken no banco
          → ✅ Se válido: Revoga token antigo
          → Gera novo JWT + novo Refresh Token
          ← Retorna novos tokens (Token Rotation)
```

### 3️⃣ **Logout**
```
Cliente → POST /logout (refreshToken)
          → Marca RefreshToken como revogado
          ← Sucesso: Token agora é inútil
          → Mesmo roubado, não funciona mais
```

---

## 💾 Próximos Passos (PASSO 13)

1. ✅ Verificar se InputModels precisa de novos modelos
2. ✅ Adicionar `RefreshTokenInputModel`, `LogoutInputModel`, `AtribuirRoleInputModel`
3. ✅ Registrar `IAutenticacaoService` no `Program.cs` (PASSO 14)
4. ✅ Criar migrations do banco (PASSO 15)

---

## 📚 Referências

- **IAutenticacaoService**: `src/NexusEcommerce.Usuario.Application/Interfaces/IAutenticacaoService.cs`
- **DTOs**: `src/NexusEcommerce.Usuario.Application/DTOs/AutenticacaoDtos.cs`
- **InputModels**: `src/NexusEcommerce.Usuario.API/Models/InputModels.cs`
- **TokenService**: `src/NexusEcommerce.Usuario.Infrastructure/Services/TokenService.cs`

---

## ✅ Checklist

- [ ] AuthController criado em `/src/NexusEcommerce.Usuario.API/Controllers/`
- [ ] 5 endpoints implementados
- [ ] InputModels adicionados
- [ ] Autorização corretamente configurada
- [ ] Exceções tratadas
- [ ] Build sem erros
- [ ] Testes passando
