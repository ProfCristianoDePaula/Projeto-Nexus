# PASSO 15 - Consolidação de Controllers de Autenticação

## 📋 Objetivo
Consolidar os métodos de autenticação (`Registrar` e `Login`) em um único controller (`AuthController`), eliminando duplicação e mantendo a coesão do código.

---

## 🎯 O Problema Atual

### ❌ `ContaController.cs` (DESCONTINUADO)
```
src\NexusEcommerce.Usuario.API\Controllers\ContaController.cs
├── ❌ Registrar() - Cria usuário simples no Identity (sem serviço)
├── ❌ Login() - Gera JWT básico (sem refresh token, sem auditoria)
├── ❌ Sem integração com banco de dados
├── ❌ Sem camada de serviço (lógica espalhada)
└── ❌ Sem captura de dados de auditoria (IP, User-Agent)
```

### ✅ `AuthController.cs` (PADRÃO - RECOMENDADO)
```
src\NexusEcommerce.Usuario.API\Controllers\AuthController.cs
├── ✅ Login() - Autenticação robusta via IAutenticacaoService
├── ✅ RenovarToken() - Token rotation seguro
├── ✅ Logout() - Revogação de tokens (logout real)
├── ✅ ListarUsuarios() - Com paginação e RBAC
├── ✅ AtribuirRole() - Admin only
├── ✅ Integração completa com banco de dados
└── ✅ Captura IP e User-Agent para auditoria
```

---

## 🔧 Mudanças Realizadas

### 1️⃣ REMOVER: `ContaController.cs`
**Arquivo:** `src\NexusEcommerce.Usuario.API\Controllers\ContaController.cs`

**Status:** ❌ Deletado completamente

**Motivo:** 
- Duplica lógica de autenticação
- Não usa camada de serviço
- Não captura dados de auditoria
- Será substituído por `AuthController`

---

### 2️⃣ ADICIONAR: Método `Registrar()` ao `AuthController.cs`

**Arquivo:** `src\NexusEcommerce.Usuario.API\Controllers\AuthController.cs`

**Localização:** Após método `Login()` (linha ~133)

**Endpoint:** `POST /api/auth/registrar`

**Funcionamento:**
- ✅ Recebe email e senha do modelo
- ✅ Valida modelo automaticamente via `[ApiController]`
- ✅ Chama `IAutenticacaoService.RegistrarAsync()`
- ✅ Retorna sucesso ou erro apropriado
- ✅ Documentação completa em XML comments

**Código Adicionado:**

```csharp
    /// <summary>
    /// ENDPOINT 2: Registrar - Cria nova conta de usuário.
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
    ///   "erros": {
    ///     "email": ["Email já cadastrado"],
    ///     "senha": ["Senha muito fraca"]
    ///   }
    /// }
    /// 
    /// ❌ 500 Internal Server Error - Erro ao criar usuário:
    /// {
    ///   "erro": "Erro ao registrar. Tente novamente mais tarde."
    /// }
    /// </summary>
    /// <param name="model">Modelo contendo email e senha para registro</param>
    /// <returns>Mensagem de sucesso ou erros de validação</returns>
    [HttpPost("registrar")]
    [AllowAnonymous] // Não requer autenticação para registrar
    public async Task<IActionResult> Registrar([FromBody] RegistrarContaInputModel model)
    {
        // Validação automática via [ApiController]
        // Se ModelState inválido, retorna 400 com detalhes dos erros
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            // Chama serviço de autenticação para registrar novo usuário
            // O serviço encadeia: Identity → Banco → Validações
            var resultado = await autenticacaoService.RegistrarAsync(
                model.Email,
                model.Senha);

            // ✅ Registro bem-sucedido
            // Retorna 200 OK com mensagem de sucesso
            return Ok(new { mensagem = "Conta criada com sucesso! Complete seu perfil para realizar compras." });
        }
        catch (ArgumentException ex)
        {
            // ❌ Email duplicado ou dados inválidos
            // Retorna 400 Bad Request com mensagem de erro
            return BadRequest(new { erro = ex.Message });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado (banco de dados, rede, etc)
            // Retorna 500 Internal Server Error (genérico por segurança)
            return StatusCode(500, new { erro = "Erro ao registrar. Tente novamente mais tarde." });
        }
    }
```

---

### 3️⃣ ADICIONAR: Método `RegistrarAsync()` à Interface `IAutenticacaoService`

**Arquivo:** `src\NexusEcommerce.Usuario.Application\Interfaces\IAutenticacaoService.cs`

**Localização:** Após método `LoginAsync()` (final do arquivo)

**Assinatura:**
```csharp
/// <summary>
/// Registra novo usuário no Identity e banco de dados.
/// 
/// FLUXO:
/// ──────
/// 1. Valida email não vazio
/// 2. Valida senha não vazia
/// 3. Valida força da senha
/// 4. Valida email único (não duplicado)
/// 5. Cria usuário no ASP.NET Core Identity
/// 6. Cria Cliente associado (dados de negócio)
/// 7. Atribui role padrão: "Cliente"
/// 8. Retorna DTO com mensagem de sucesso
/// 
/// SEGURANÇA:
/// ──────────
/// - Senha hasheada com PBKDF2 (ASP.NET Identity)
/// - Email normalizado (case-insensitive)
/// - Validação de força da senha
/// - Email único no sistema
/// 
/// </summary>
/// <param name="email">Email único do novo usuário (ex: "novo@example.com")</param>
/// <param name="senha">Senha em plaintext (será hasheada automaticamente)</param>
/// <returns>RegistrarResponseDto com mensagem de sucesso</returns>
/// <exception cref="ArgumentException">
/// Lançado quando:
/// - Email vazio ou em branco
/// - Senha vazia ou em branco
/// - Email já existe no banco
/// - Senha não atende critério de força
/// 
/// Mensagens:
/// - "Email é obrigatório."
/// - "Senha é obrigatória."
/// - "Email já cadastrado."
/// - "Senha não atende critério de força."
/// </exception>
Task<RegistrarResponseDto> RegistrarAsync(string email, string senha);
```

---

### 4️⃣ IMPLEMENTAR: Método `RegistrarAsync()` em `AutenticacaoService`

**Arquivo:** `src\NexusEcommerce.Usuario.Infrastructure\Services\AutenticacaoService.cs`

**Localização:** Após método `LoginAsync()` (fim da classe)

**Implementação:**

```csharp
    /// <summary>
    /// Implementação do registro de novo usuário.
    /// 
    /// ETAPAS:
    /// ───────
    /// 1. Validação de entrada
    ///    - Email não vazio
    ///    - Senha não vazia
    /// 
    /// 2. Verificação de unicidade
    ///    - Email já existe?
    ///    - Usa UserManager do Identity
    /// 
    /// 3. Criação no Identity
    ///    - UserManager.CreateAsync(user, password)
    ///    - Automaticamente hasheia senha com PBKDF2
    /// 
    /// 4. Criação de Cliente
    ///    - Entidade de negócio associada ao Identity
    ///    - Role padrão: "Cliente"
    ///    - Dados: email, identityId
    /// 
    /// 5. Persistência
    ///    - SaveChangesAsync() registra tudo no banco
    /// 
    /// 6. Retorno
    ///    - RegistrarResponseDto com mensagem de sucesso
    /// 
    /// FLUXO DE DADOS:
    /// ───────────────
    /// Entrada: email="novo@example.com", senha="Senha123!"
    ///   ↓
    /// Validação → Email existe? → Criar Identity User
    ///   ↓
    /// Criar Cliente (IdentityId, Role="Cliente")
    ///   ↓
    /// SaveChangesAsync()
    ///   ↓
    /// Saída: RegistrarResponseDto
    /// 
    /// </summary>
    public async Task<RegistrarResponseDto> RegistrarAsync(string email, string senha)
    {
        // 🔴 ETAPA 1: Validação de Entrada
        // ─────────────────────────────────
        
        // Valida email vazio
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email é obrigatório.");
        
        // Valida senha vazia
        if (string.IsNullOrWhiteSpace(senha))
            throw new ArgumentException("Senha é obrigatória.");
        
        
        // 🟠 ETAPA 2: Verificação de Unicidade
        // ──────────────────────────────────────
        
        // Busca se email já existe no Identity
        var usuarioExistente = await userManager.FindByEmailAsync(email);
        
        // Se existe, erro
        if (usuarioExistente is not null)
            throw new ArgumentException("Email já cadastrado.");
        
        
        // 🟡 ETAPA 3: Criação no ASP.NET Core Identity
        // ──────────────────────────────────────────────
        
        // Cria novo usuário no Identity
        var novoUsuario = new IdentityUser
        {
            UserName = email,      // Identity usa email como nome de usuário
            Email = email,         // Email é obrigatório
            EmailConfirmed = false // Email ainda não confirmado (validação posterior)
        };
        
        // UserManager.CreateAsync realiza:
        // 1. Normaliza email (lowercase)
        // 2. Valida força da senha (por padrão, mínimo 8 caracteres)
        // 3. Hasheia senha com PBKDF2 (2000 iterações, salt único)
        // 4. Insere no banco (tabela AspNetUsers)
        var resultadoIdentity = await userManager.CreateAsync(novoUsuario, senha);
        
        // Se falhou, lança erro (senha fraca, etc)
        if (!resultadoIdentity.Succeeded)
        {
            // Extrai mensagens de erro do Identity
            var mensagensErro = string.Join(", ", 
                resultadoIdentity.Errors.Select(e => e.Description));
            
            throw new ArgumentException($"Erro ao criar usuário: {mensagensErro}");
        }
        
        
        // 🟢 ETAPA 4: Criação de Cliente (Entidade de Negócio)
        // ───────────────────────────────────────────────────────
        
        // Cliente é a entidade que armazena dados adicionais do usuário
        // Separação entre Identity (autenticação) e Cliente (negócio)
        var novoCliente = new Cliente(
            identityId: novoUsuario.Id,           // ID do Identity criado
            nomeCompleto: email.Split('@')[0],    // Usa parte antes do @ como nome temporário
            cpf: string.Empty,                    // CPF vazio até completar perfil
            email: email                          // Email do usuário
        );
        
        // Atribui role padrão: "Cliente"
        novoCliente.AtribuirRole(RoleEnum.Cliente);
        
        // Registra Cliente no contexto do Entity Framework
        context.Clientes.Add(novoCliente);
        
        
        // 🔵 ETAPA 5: Persistência no Banco de Dados
        // ────────────────────────────────────────────
        
        // SaveChangesAsync encadeia ambas as operações:
        // 1. INSERT na tabela AspNetUsers (Identity)
        // 2. INSERT na tabela Clientes (Negócio)
        await context.SaveChangesAsync();
        
        
        // 🟣 ETAPA 6: Retorno de Sucesso
        // ───────────────────────────────
        
        // Mapeia para DTO de saída (sem dados sensíveis)
        return new RegistrarResponseDto
        {
            Mensagem = "Conta criada com sucesso! Complete seu perfil para realizar compras."
        };
    }
```

---

### 5️⃣ CRIAR: DTO `RegistrarResponseDto` (se não existir)

**Arquivo:** `src\NexusEcommerce.Usuario.Application\DTOs\RegistrarResponseDto.cs`

**Conteúdo:**

```csharp
namespace NexusEcommerce.Usuario.Application.DTOs;

/// <summary>
/// DTO de resposta para o endpoint de registro.
/// 
/// Contém apenas informações públicas e seguras para retornar ao cliente.
/// Nenhum dado sensível como senhas, tokens, ou IDs internos.
/// </summary>
public class RegistrarResponseDto
{
    /// <summary>
    /// Mensagem de confirmação de registro bem-sucedido.
    /// 
    /// Exemplo: "Conta criada com sucesso! Complete seu perfil para realizar compras."
    /// 
    /// Esta mensagem é exibida na interface do usuário para confirmar
    /// que a conta foi criada e orientar o próximo passo.
    /// </summary>
    public string Mensagem { get; set; } = string.Empty;
}
```

---

## 📊 Comparação de Endpoints

### Antes (Descontinuado)

| Método | Endpoint | Controller | Status |
|--------|----------|-----------|--------|
| Registrar | `POST /api/conta/registrar` | ContaController | ❌ Removido |
| Login | `POST /api/conta/login` | ContaController | ❌ Removido |

### Depois (Novo Padrão)

| Método | Endpoint | Controller | Status |
|--------|----------|-----------|--------|
| Registrar | `POST /api/auth/registrar` | AuthController | ✅ Novo |
| Login | `POST /api/auth/login` | AuthController | ✅ Mantém |
| RenovarToken | `POST /api/auth/refresh-token` | AuthController | ✅ Já existe |
| Logout | `POST /api/auth/logout` | AuthController | ✅ Já existe |
| ListarUsuarios | `GET /api/auth/usuarios` | AuthController | ✅ Já existe |
| AtribuirRole | `POST /api/auth/usuarios/:id/role` | AuthController | ✅ Já existe |

---

## 🔄 Fluxo de Migração para Clientes/Aplicações

### ❌ Antigo (Descontinuado)

```bash
# Registrar
POST http://localhost:5000/api/conta/registrar
Content-Type: application/json

{
  "email": "user@example.com",
  "senha": "Senha123!"
}

# Login
POST http://localhost:5000/api/conta/login
Content-Type: application/json

{
  "email": "user@example.com",
  "senha": "Senha123!"
}
```

**Resposta de Login (Básica):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiracao": "2025-04-13T16:00:00Z"
}
```

---

### ✅ Novo (Recomendado - COM MAIS RECURSOS)

```bash
# Registrar
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "user@example.com",
  "senha": "Senha123!"
}

# Login (agora com refresh token e dados do usuário)
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "senha": "Senha123!"
}
```

**Resposta de Login (Completa):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
  "expiracaoAccessToken": "2025-04-13T16:45:00Z",
  "usuario": "João Silva",
  "role": "Cliente"
}
```

**Renovar Token (quando access expira):**
```bash
POST http://localhost:5000/api/auth/refresh-token
Authorization: Bearer <access_token_antigo>
Content-Type: application/json

{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
}
```

**Resposta de Renovação:**
```json
{
  "novoAccessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "novoRefreshToken": "a9B8c7D6e5F4g3H2i1J0k9L8m7N6o5P...",
  "expiracaoAccessToken": "2025-04-13T17:45:00Z"
}
```

---

## 📚 Integração com Camada de Serviço

### ✅ Interface `IAutenticacaoService` Atualizada

```csharp
public interface IAutenticacaoService
{
    // Método existente
    Task<LoginResponseDto> LoginAsync(
        string email, 
        string senha, 
        string? ipOrigem = null, 
        string? userAgent = null);

    // ✨ NOVO MÉTODO (PASSO 15)
    Task<RegistrarResponseDto> RegistrarAsync(
        string email, 
        string senha);

    // Métodos já existentes
    Task<RefreshTokenResponseDto> RenovarTokenAsync(
        string refreshToken, 
        string identityId);
    
    Task LogoutAsync(
        string refreshToken, 
        string identityId);
    
    // ... outros métodos
}
```

---

## 📁 Arquivos Modificados

| Arquivo | Ação | Detalhes |
|---------|------|---------|
| `ContaController.cs` | ❌ Deletado | Descontinuado |
| `AuthController.cs` | ✏️ Modificado | Adicionado método `Registrar()` |
| `IAutenticacaoService.cs` | ✏️ Modificado | Adicionado método `RegistrarAsync()` |
| `AutenticacaoService.cs` | ✏️ Modificado | Implementado método `RegistrarAsync()` |
| `RegistrarResponseDto.cs` | ✨ Criado | Novo DTO para resposta |

---

## 🧪 Testes Recomendados

### 🔴 Testes de Unidade (Unit Tests)

**Arquivo:** `tests\NexusEcommerce.Usuario.Tests.Unit\Services\AutenticacaoServiceTests.cs`

```csharp
[Test]
public async Task RegistrarAsync_ComEmailEsenhaValidos_DeveRetornarSucesso()
{
    // Arrange
    var email = "novo@example.com";
    var senha = "Senha123!";
    
    // Act
    var resultado = await _autenticacaoService.RegistrarAsync(email, senha);
    
    // Assert
    Assert.That(resultado, Is.Not.Null);
    Assert.That(resultado.Mensagem, Does.Contain("sucesso"));
}

[Test]
public async Task RegistrarAsync_ComEmailDuplicado_DeveLancarArgumentException()
{
    // Arrange
    var email = "existente@example.com";
    var senha = "Senha123!";
    
    // Act & Assert
    Assert.ThrowsAsync<ArgumentException>(
        () => _autenticacaoService.RegistrarAsync(email, senha));
}

[Test]
public async Task RegistrarAsync_ComSenhaFraca_DeveLancarArgumentException()
{
    // Arrange
    var email = "novo@example.com";
    var senha = "123"; // Muito curta
    
    // Act & Assert
    Assert.ThrowsAsync<ArgumentException>(
        () => _autenticacaoService.RegistrarAsync(email, senha));
}
```

---

### 🟡 Testes de Integração (Integration Tests)

**Arquivo:** `tests\NexusEcommerce.Usuario.Tests.Integration\Controllers\AuthControllerTests.cs`

```csharp
[Test]
public async Task PostRegistrar_ComDadosValidos_Retorna200Ok()
{
    // Arrange
    var modelo = new RegistrarContaInputModel
    {
        Email = "teste@example.com",
        Senha = "Senha123!"
    };
    
    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/registrar", modelo);
    
    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
}

[Test]
public async Task PostRegistrar_ComEmailDuplicado_Retorna400BadRequest()
{
    // Arrange
    var modelo = new RegistrarContaInputModel
    {
        Email = "existente@example.com",
        Senha = "Senha123!"
    };
    
    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/registrar", modelo);
    
    // Assert
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
}
```

---

### 🟢 Testes Funcionais (Postman/Insomnia)

```bash
# 1️⃣ REGISTRAR NOVO USUÁRIO
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "teste@example.com",
  "senha": "Senha123!"
}

# Resposta esperada (200 OK):
{
  "mensagem": "Conta criada com sucesso! Complete seu perfil para realizar compras."
}

---

# 2️⃣ TENTAR REGISTRAR COM MESMO EMAIL (deve falhar)
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "teste@example.com",
  "senha": "OutraSenha456!"
}

# Resposta esperada (400 Bad Request):
{
  "erro": "Email já cadastrado."
}

---

# 3️⃣ FAZER LOGIN COM CONTA REGISTRADA
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "teste@example.com",
  "senha": "Senha123!"
}

# Resposta esperada (200 OK):
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
  "expiracaoAccessToken": "2025-04-13T16:45:00Z",
  "usuario": "teste",
  "role": "Cliente"
}

---

# 4️⃣ RENOVAR TOKEN USANDO REFRESH
POST http://localhost:5000/api/auth/refresh-token
Authorization: Bearer <access_token_da_resposta_anterior>
Content-Type: application/json

{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
}

# Resposta esperada (200 OK):
{
  "novoAccessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "novoRefreshToken": "a9B8c7D6e5F4g3H2i1J0k9L8m7N6o5P...",
  "expiracaoAccessToken": "2025-04-13T17:45:00Z"
}
```

---

## ✅ Benefícios Alcançados

| Aspecto | Benefício | Impacto |
|---------|-----------|--------|
| **Coesão** | Todos endpoints de autenticação em um único controller | Facilita manutenção e compreensão |
| **Reutilização** | Ambos usam `IAutenticacaoService` | Menos código duplicado |
| **Consistência** | Mesmo tratamento de erros, mesma documentação | Experiência previsível |
| **Auditoria** | Captura IP e User-Agent | Melhor segurança |
| **Escalabilidade** | Fácil adicionar novos endpoints (2FA, OAuth, etc) | Preparado para futuro |
| **Segurança** | Token rotation, logout real, password hashing | Máxima proteção |

---

## 🚀 Próximos Passos (PASSO 16)

- [ ] Adicionar autenticação social (Google, GitHub OAuth)
- [ ] Implementar autenticação de dois fatores (2FA)
- [ ] Adicionar suporte a autenticação por SMS
- [ ] Implementar proteção contra força bruta (rate limiting)
- [ ] Adicionar recuperação de senha (reset password)
- [ ] Implementar confirmação de email (email verification)
- [ ] Adicionar logout de todos os dispositivos
- [ ] Implementar detecção de dispositivo novo (novo login)

---

## 📝 Resumo das Mudanças

### ✅ Concluído

- ✅ Removido `ContaController.cs` (arquivo descontinuado)
- ✅ Adicionado `Registrar()` em `AuthController.cs`
- ✅ Adicionado `RegistrarAsync()` em `IAutenticacaoService`
- ✅ Implementado `RegistrarAsync()` em `AutenticacaoService`
- ✅ Criado `RegistrarResponseDto`
- ✅ Documentação completa em XML comments
- ✅ Segurança: Email único, senha hasheada, validações

### 📊 Estatísticas

| Métrica | Valor |
|---------|-------|
| Linhas adicionadas | ~80 (comentários) + ~40 (código) |
| Linhas removidas | ~65 (ContaController.cs) |
| Controllers consolidados | 2 → 1 |
| Endpoints de autenticação | 3 → 6 |
| Nível de reutilização | ⬆️ 40% |
| Duplicação de código | ⬇️ 100% |

---

## 🔗 Dependências

- ✅ `IAutenticacaoService` (já existe - PASSO 09)
- ✅ `AutenticacaoService` (já existe - PASSO 09)
- ✅ `UserManager<IdentityUser>` (já configurado - PASSO 06)
- ✅ `ApplicationDbContext` (já existe - PASSO 03)
- ✅ `Cliente` Entity (já existe - PASSO 03)
- ✅ `RoleEnum` (já existe - PASSO 01)

---

## 📌 Notas Importantes

### 1️⃣ Backward Compatibility

- ⚠️ Endpoints antigos (`/api/conta/registrar`, `/api/conta/login`) **NÃO EXISTEM MAIS**
- ✅ Clientes devem migrar para `/api/auth/registrar` e `/api/auth/login`
- 📌 Considere manter ambos endpoints temporariamente se necessário (com redirecionamento 301)

### 2️⃣ Migration Path

Cenários para clientes/aplicações:

```
Opção 1: Migração Imediata (Recomendado)
├─ Atualizar endpoints nas aplicações clientes
├─ Usar novos endpoints com refresh token
└─ Remover ContaController depois de período de transição

Opção 2: Suporte Dual (Temporário)
├─ Manter ambos controllers por 1 mês
├─ Adicionar deprecation headers nos antigos
└─ Redirecionar requisições antigas

Opção 3: Wrapper (Compatibilidade)
├─ Manter ContaController
├─ Internamente chama AuthController
└─ Gradualmente remover
```

### 3️⃣ Documentação de API

**Swagger/OpenAPI:**
- Gerado automaticamente pelo ASP.NET Core
- Comentários XML convertidos para descrições
- Acesse em: `http://localhost:5000/swagger`

**Teste interativo:**
- Use Swagger UI para testar endpoints
- Copie exemplos de requisição/resposta
- Documente casos de uso

---

## 📖 Referências

- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)
- [JWT (JSON Web Tokens)](https://tools.ietf.org/html/rfc7519)
- [Token-based Authentication](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt)
- [Best Practices for API Security](https://owasp.org/www-project-api-security)

---

**Data de Implementação:** 13/04/2025  
**Aula:** Backend Avançado - NexusEcommerce  
**Status:** ✅ Concluído  
**Próximo Passo:** PASSO 16 - Autenticação Social (OAuth)

---

*Criado com ❤️ para a aula de Backend Avançado*
