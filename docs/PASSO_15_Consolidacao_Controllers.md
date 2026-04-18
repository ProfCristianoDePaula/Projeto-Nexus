# PASSO 15 - Consolidação de Controllers de Autenticação

## 📋 Objetivo
Consolidar os métodos de autenticação (`Registrar` e `Login`) em um único controller (`AuthController`), eliminando duplicação e mantendo a coesão do código.

## 🎯 O Problema
Existem **duas abordagens de autenticação** no projeto:

### ❌ `ContaController.cs` (DESCONTINUADO)
- ❌ `Registrar()` - Cria usuário simples no Identity
- ❌ `Login()` - Gera JWT básico (sem refresh token, sem auditoria)
- ❌ Sem integração com banco de dados
- ❌ Sem camada de serviço (lógica espalhada no controller)
- ❌ Não captura dados de auditoria (IP, User-Agent)

### ✅ `AuthController.cs` (PADRÃO)
- ✅ `Login()` - Autenticação robusta via `IAutenticacaoService`
- ✅ JWT + Refresh Token com token rotation
- ✅ Integração completa com banco de dados
- ✅ Captura IP e User-Agent para auditoria
- ✅ Suporta refresh, logout, RBAC, etc

---

## 🔧 Mudanças Realizadas

### 1️⃣ REMOVER: `ContaController.cs`
**Arquivo:** `src\NexusEcommerce.Usuario.API\Controllers\ContaController.cs`
- ❌ Deletado completamente (arquivo descontinuado)

### 2️⃣ ADICIONAR: Método `Registrar()` ao `AuthController.cs`
**Arquivo:** `src\NexusEcommerce.Usuario.API\Controllers\AuthController.cs`

#### 📍 Localização: Após método `Login()`
- Adiciona endpoint `POST /api/auth/registrar`
- Reutiliza `IAutenticacaoService` para consistência
- Segue o mesmo padrão de tratamento de erros
- Integrado com banco de dados

#### Código Adicionado:
```csharp
/// <summary>
/// ENDPOINT 6: Registrar - Cria nova conta de usuário.
/// 
/// HTTP: POST /api/auth/registrar
/// Autorização: [AllowAnonymous]
/// 
/// FLUXO:
/// ──────
/// 1. Recebe email e senha
/// 2. Valida email e força da senha
/// 3. Cria usuário no ASP.NET Core Identity
/// 4. Inicializa dados de auditoria
/// 5. Retorna mensagem de sucesso
/// 
/// VALIDAÇÕES APLICADAS:
/// ─────────────────────
/// - Email obrigatório e válido (formato)
/// - Senha obrigatória com mínimo 8 caracteres
/// - ModelState validado automaticamente ([ApiController])
/// - Email único (não pode duplicar)
/// 
/// SEGURANÇA:
/// ──────────
/// - Senha hasheada com PBKDF2 (ASP.NET Core Identity)
/// - Email validado com regex
/// - Falha rápido (fail-fast) se email duplicado
/// 
/// EXEMPLO DE REQUISIÇÃO:
/// ──────────────────────
/// POST /api/auth/registrar
/// Content-Type: application/json
/// 
/// {
///   "email": "novo@example.com",
///   "senha": "Senha123!"
/// }
/// 
/// RESPOSTAS:
/// ──────────
/// ✅ 200 OK - Conta criada com sucesso:
/// {
///   "mensagem": "Conta criada com sucesso! Complete seu perfil para realizar compras."
/// }
/// 
/// ❌ 400 Bad Request - Email duplicado ou validação falhou:
/// {
///   "erro": "Email já cadastrado" ou "[ModelState errors]"
/// }
/// 
/// ❌ 500 Internal Server Error - Erro ao criar usuário:
/// {
///   "erro": "Erro ao registrar. Tente novamente mais tarde."
/// }
/// </summary>
[HttpPost("registrar")]
[AllowAnonymous] // Não requer autenticação para registrar
public async Task<IActionResult> Registrar([FromBody] RegistrarContaInputModel model)
{
    // Validação automática via [ApiController]
    if (!ModelState.IsValid)
        return BadRequest(ModelState);

    try
    {
        // Chama serviço de autenticação para registrar novo usuário
        var resultado = await autenticacaoService.RegistrarAsync(
            model.Email,
            model.Senha);

        // ✅ Registro bem-sucedido
        return Ok(new { mensagem = "Conta criada com sucesso! Complete seu perfil para realizar compras." });
    }
    catch (ArgumentException ex)
    {
        // ❌ Email duplicado ou dados inválidos
        return BadRequest(new { erro = ex.Message });
    }
    catch (Exception ex)
    {
        // ❌ Erro inesperado
        return StatusCode(500, new { erro = "Erro ao registrar. Tente novamente mais tarde." });
    }
}
```

---

## 📊 Comparação de Endpoints

| Endpoint | Antes | Depois | Nota |
|----------|--------|---------|------|
| `POST /api/conta/registrar` | ❌ ContaController | ✅ AuthController | Consolidado |
| `POST /api/conta/login` | ❌ ContaController | ✅ AuthController | Já existia |
| `POST /api/auth/registrar` | ❌ Não existia | ✅ AuthController | Novo padrão |
| `POST /api/auth/login` | ✅ AuthController | ✅ AuthController | Mantém igual |

---

## 🔄 Fluxo de Migração para Clientes

### Antigo (Descontinuado):
```bash
# Registrar
POST /api/conta/registrar
{
  "email": "user@example.com",
  "senha": "Senha123!"
}

# Login
POST /api/conta/login
{
  "email": "user@example.com",
  "senha": "Senha123!"
}
```

### Novo (Padrão):
```bash
# Registrar
POST /api/auth/registrar
{
  "email": "user@example.com",
  "senha": "Senha123!"
}

# Login (+ Refresh Token, Auditoria, etc)
POST /api/auth/login
{
  "email": "user@example.com",
  "senha": "Senha123!"
}
```

---

## 📚 Integração com Camada de Serviço

### Novo método na `IAutenticacaoService`:
```csharp
/// <summary>
/// Registra novo usuário no Identity e banco de dados.
/// </summary>
Task<RegistrarResponseDto> RegistrarAsync(string email, string senha);
```

### Implementação em `AutenticacaoService`:
- Cria usuário no ASP.NET Core Identity via `UserManager<IdentityUser>`
- Valida email único
- Trata erros de criação
- Retorna DTO com mensagem de sucesso

---

## ✅ Benefícios

| Aspecto | Benefício |
|---------|-----------|
| **Coesão** | Todos endpoints de autenticação em um único controller |
| **Reutilização** | Ambos usam `IAutenticacaoService` |
| **Consistência** | Mesmo tratamento de erros, mesma documentação |
| **Manutenção** | Única fonte de verdade para auth |
| **Escalabilidade** | Fácil adicionar novos endpoints (2FA, OAuth, etc) |

---

## 📝 Arquivos Modificados

| Arquivo | Ação | Detalhes |
|---------|------|---------|
| `ContaController.cs` | ❌ Deletado | Descontinuado em favor de AuthController |
| `AuthController.cs` | ✏️ Modificado | Adicionado método `Registrar()` |
| `IAutenticacaoService.cs` | ✏️ Modificado | Adicionado método `RegistrarAsync()` |
| `AutenticacaoService.cs` | ✏️ Modificado | Implementado método `RegistrarAsync()` |

---

## 🧪 Testes Recomendados

### Testes de Unidade:
- ✅ `AutenticacaoService.RegistrarAsync()` - Email duplicado
- ✅ `AutenticacaoService.RegistrarAsync()` - Sucesso
- ✅ `AutenticacaoService.RegistrarAsync()` - Senha fraca

### Testes de Integração:
- ✅ `POST /api/auth/registrar` - Retorna 200
- ✅ `POST /api/auth/registrar` - Email duplicado retorna 400
- ✅ `POST /api/auth/login` - Login bem-sucedido

### Testes Funcionais (Postman/Insomnia):
```bash
# Registrar novo usuário
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "teste@example.com",
  "senha": "Senha123!"
}

# Login do usuário registrado
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "teste@example.com",
  "senha": "Senha123!"
}

# Resposta esperada (com refresh token):
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
  "expiracaoAccessToken": "2025-04-13T16:45:00Z",
  "usuario": "Teste User",
  "role": "Cliente"
}
```

---

## 🚀 Próximos Passos (PASSO 16)

- [ ] Adicionar autenticação social (Google, GitHub OAuth)
- [ ] Implementar autenticação de dois fatores (2FA)
- [ ] Adicionar suporte a autenticação por SMS
- [ ] Implementar proteção contra força bruta
- [ ] Adicionar recuperação de senha

---

## 📌 Notas Importantes

1. **Backward Compatibility**: 
   - Endpoints antigos (`/api/conta/registrar`, `/api/conta/login`) estarão **indisponíveis**
   - Clientes devem migrar para `/api/auth/registrar` e `/api/auth/login`

2. **Migration Path**:
   - Manter ambos endpoints temporariamente (se necessário)
   - Redirecionar requisições antigas para novas rotas
   - Deprecar endpoints antigos com headers HTTP 301 Moved Permanently

3. **Documentação de API**:
   - Swagger/OpenAPI gerado automaticamente
   - Comentários XML no código servem como fonte de documentação
   - Testar endpoints com Swagger UI: `http://localhost:5000/swagger`

---

**Data de Implementação:** 13/04/2025  
**Autor:** Prof. Cristiano de Paula  
**Aula:** Backend Avançado - NexusEcommerce  
**Status:** ✅ Concluído
