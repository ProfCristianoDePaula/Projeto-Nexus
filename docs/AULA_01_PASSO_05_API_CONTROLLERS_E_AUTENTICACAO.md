# 🎯 AULA 01 - PASSO 05: Camada API - Controllers e Autenticação JWT

## 👨‍🏫 Contexto do Instrutor

> *"A API é o portal do mundo externo para o nosso sistema. Aqui, HTTP encontra C#. O segredo é manter a lógica de negócio no Domínio, não no Controller. O Controller é apenas um 'tradutor' entre HTTP e nossas interfaces."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Implementar a **camada API** com:

✅ Controllers que orquestram requisições HTTP<br />
✅ Autenticação via Identity + JWT (tokens)<br />
✅ Autorização com `[Authorize]` attribute<br />
✅ Input Models com validação de DTOs<br />
✅ Tratamento de exceções específicas<br />
✅ Segurança: Extração de identityId do token (nunca do JSON)<br />

Ao final deste passo, você terá:

✅ Arquivo `Models/InputModels.cs` - DTOs de entrada validados<br />
✅ Arquivo `Controllers/ContaController.cs` - Registrar e Login com JWT<br />
✅ Arquivo `Controllers/ClientesController.cs` - Completar perfil (autenticado)<br />
✅ Configuração de JWT em Program.cs<br />
✅ Endpoints prontos para consumo por frontend<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ Controllers: Tradutores HTTP → C#

```text
REQUISIÇÃO HTTP
    ↓
┌──────────────────────────┐
│ ClientesController       │
│ [Authorize]              │
│ [Route("api/clientes")]  │
│                          │
│ [HttpPost("")]           │
│ public IActionResult ... │
└──────────────────────────┘
    ↓
Chama IClienteService (Application)
    ↓
Retorna IActionResult (HTTP)
    ↓
RESPOSTA HTTP (200, 400, 401, etc)

PAPEL DO CONTROLLER:
✓ Extrai dados da requisição (body, query, headers)
✓ Valida DTOs de entrada
✓ Chama camada Application
✓ Trata exceções
✓ Retorna status HTTP apropriado
✓ NUNCA contém lógica de negócio (isso é Application/Domain!)

ANTI-PATTERN:
❌ Lógica de regra (se CPF inválido...) no Controller
❌ DbContext diretamente no Controller
❌ SQL queries no Controller
❌ Validações customizadas (use FluentValidation)
```

---

### 2️⃣ Autenticação vs Autorização

```text
AUTENTICAÇÃO = "Quem você é?"
├─ Identity + JWT
├─ Usuário fornece email + senha
├─ Sistema valida e gera token
└─ Exemplo: Login endpoint

AUTORIZAÇÃO = "O que você pode fazer?"
├─ [Authorize] attribute
├─ Verifica se o token é válido
├─ Verifica se o usuário tem permissão
└─ Exemplo: CompletarPerfil endpoint (apenas autenticados)

FLUXO TÍPICO:

1️⃣ AUTENTICAÇÃO
┌─────────────────────┐
│ POST /api/conta/login
│ { email, senha }    │
└─────────────────────┘
         ↓
   UserManager.CheckPasswordAsync()
         ↓
   Se válido:
   gera JWT Token
         ↓
   Retorna: { token, expiracao }

2️⃣ AUTORIZAÇÃO
┌──────────────────────────────┐
│ POST /api/clientes/perfil    │
│ Header: Authorization: Bearer {TOKEN}
│ Body: { nome, cpf, cep }     │
└──────────────────────────────┘
         ↓
   [Authorize] valida token
         ↓
   Se válido:
   extrai identityId do token
         ↓
   Chama service

3️⃣ OPERAÇÃO AUTENTICADA
┌─────────────────────────┐
│ Cliente criado com      │
│ identityId do token     │
│ (NUNCA do JSON!)        │
└─────────────────────────┘
```

---

### 3️⃣ JWT (JSON Web Token)

```text
TOKEN ESTRUTURA:
┌─────────────────────────────────────────────────────┐
│ eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9              │ ← HEADER
│ eyJzdWIiOiJ1c2VyLWlkIiwibmFtZSI6IkpvaG4In0       │ ← PAYLOAD (Claims)
│ SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c       │ ← SIGNATURE
└─────────────────────────────────────────────────────┘

DECODIFICANDO (site: jwt.io):
Header:  { "alg": "HS256", "typ": "JWT" }
Payload: { 
  "sub": "user-123",
  "name": "João",
  "iat": 1516239022,
  "exp": 1516325422
}
Signature: Validado com Secret Key (servidor)

BENEFÍCIOS:
✅ Stateless (sem sessões no servidor)
✅ Escalável (múltiplos servidores)
✅ Móvel-friendly (transmitido em header)
✅ CORS-friendly (não depende de cookies)

FLUXO:
Cliente
   ↓
POST /login { email, senha }
   ↓
Servidor valida email+senha
   ↓
Gera JWT com Claims (id, email, role)
   ↓
Retorna token
   ↓
Cliente armazena em localStorage/sessionStorage
   ↓
Próximas requisições:
Header: Authorization: Bearer {token}
   ↓
[Authorize] valida assinatura
   ↓
Extrai claims do token
   ↓
Operação autorizada!
```

---

### 4️⃣ Input Models: DTOs com Validação

```text
DIFERENÇA ENTRE DTOs:

APPLICATION:
├─ ClienteResponseDto (Output - response)
├─ CompletarPerfilDto (Output - interno)
└─ EnderecoDto (Output - interno)

API:
├─ RegistrarContaInputModel (Input - request)
├─ CompletarPerfilInputModel (Input - request)
└─ LoginInputModel (Input - request)

REGRA:
- Input Models: Validação via [Required], [EmailAddress], etc
- Application DTOs: Sem atributos (clean)
- Mapping: Controller mapeia InputModel → ApplicationDto

EXEMPLO:

// API Layer (com validação)
public class CompletarPerfilInputModel
{
    [Required] public required string NomeCompleto { get; set; }
    [Required] public required string Cpf { get; set; }
    [StringLength(11)] public required string Cep { get; set; }
}

// Application Layer (clean)
public record CompletarPerfilDto(
    string NomeCompleto,
    string Cpf,
    string Cep,
    string NumeroEndereco
);

// No Controller
[HttpPost]
public async Task<IActionResult> CompletarPerfil(
    [FromBody] CompletarPerfilInputModel input)  // ← Validação automática!
{
    // Se chegou aqui, ModelState.IsValid é garantido
    var dto = new CompletarPerfilDto(
        input.NomeCompleto,
        input.Cpf,
        input.Cep,
        input.NumeroEndereco
    );
    
    var resultado = await _service.CriarClienteAsync(..., dto);
    return Ok(resultado);
}
```

---

### 5️⃣ Segurança: Identidade do Token (Nunca do JSON!)

```text
RISCO CRÍTICO: Confiar no ID vindo do JSON

❌ CÓDIGO INSEGURO:
[HttpPost]
public async Task<IActionResult> CompletarPerfil(
    [FromBody] CompletarPerfilInputModel model,
    [FromQuery] string identityId)  // ← DANGER!
{
    // Frontend pode enviar qualquer identityId
    // POST /api/clientes/completar-perfil?identityId=admin-123
    // "Pirateamos" outro usuário!
}

✅ CÓDIGO SEGURO:
[Authorize]
[HttpPost]
public async Task<IActionResult> CompletarPerfil(
    [FromBody] CompletarPerfilInputModel model)
{
    // Extrai do token validado (servidor assinou)
    var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    // Agora é impossível forjar outro usuário!
}

CLAIMS NO TOKEN:
┌────────────────────────────────────┐
│ JWT Claims (do token):             │
│                                    │
│ ClaimTypes.NameIdentifier = userId │ ← Usamos isso!
│ ClaimTypes.Email = email           │ ← E isso
│ ClaimTypes.Role = "admin"          │ ← E isso para autorização
│ JwtRegisteredClaimNames.Jti = id   │ ← e isso
└────────────────────────────────────┘

EXTRAÇÃO SEGURA:
var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
var email = User.FindFirstValue(ClaimTypes.Email);
var role = User.FindFirstValue(ClaimTypes.Role);

// NUNCA vir do JSON:
// var identityId = model.IdentityId;  ❌
```

---

## 🔍 Detalhes: Implementação Passo-a-Passo

### PASSO 1: Criar Input Models

📁 **Localização:** `src/NexusEcommerce.Usuario.API/Models/InputModels.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace NexusEcommerce.Usuario.API.Models;

/// <summary>
/// RegistrarContaInputModel: DTO de entrada para registro de conta.
/// 
/// Validações aqui (API layer):
/// - [Required]: Campo obrigatório
/// - [EmailAddress]: Valida formato de email
/// - [MinLength]: Valida tamanho mínimo
/// 
/// O ASP.NET [ApiController] valida automaticamente e retorna 400 se inválido.
/// 
/// Fluxo:
/// 1. Frontend envia: { email, senha }
/// 2. ModelBinder deserializa para RegistrarContaInputModel
/// 3. Validadores rodam
/// 4. Se inválido: retorna 400 Bad Request (automático!)
/// 5. Se válido: UserManager.CreateAsync cria usuário
/// </summary>
public class RegistrarContaInputModel
{
    /// <summary>
    /// Email do usuário (será username também).
    /// 
    /// Validações:
    /// - [Required]: Sem email, retorna erro
    /// - [EmailAddress]: Deve ter @ e domínio
    /// 
    /// Exemplo:
    /// - ✅ joao@example.com
    /// - ❌ joaoexample.com (sem @)
    /// - ❌ "" (vazio)
    /// </summary>
    [Required(ErrorMessage = "E-mail é obrigatório")]
    [EmailAddress(ErrorMessage = "E-mail com formato inválido")]
    public required string Email { get; set; }

    /// <summary>
    /// Senha do usuário.
    /// 
    /// Validações:
    /// - [Required]: Sem senha, retorna erro
    /// - [MinLength(8)]: Mínimo 8 caracteres
    /// 
    /// Identity também valida:
    /// - Maiúsculas, minúsculas, dígitos, caracteres especiais
    ///   (configurável em Program.cs)
    /// 
    /// Exemplo:
    /// - ✅ SenhaForte123!
    /// - ❌ 123456 (menos de 8 caracteres)
    /// - ❌ "12345678" (sem mistura de maiúsculas/minúsculas)
    /// </summary>
    [Required(ErrorMessage = "Senha é obrigatória")]
    [MinLength(8, ErrorMessage = "A senha deve ter no mínimo 8 caracteres")]
    public required string Senha { get; set; }
}

/// <summary>
/// LoginInputModel: DTO de entrada para login.
/// 
/// Validações:
/// - Email e senha obrigatórios
/// - Email deve ter formato válido
/// 
/// Resposta (se bem-sucedido):
/// { token, expiracao }
/// 
/// Resposta (se falhar):
/// { erro: "Credenciais inválidas" }
/// </summary>
public class LoginInputModel
{
    [Required(ErrorMessage = "E-mail é obrigatório")]
    [EmailAddress(ErrorMessage = "E-mail com formato inválido")]
    public required string Email { get; set; }

    [Required(ErrorMessage = "Senha é obrigatória")]
    public required string Senha { get; set; }
}

/// <summary>
/// CompletarPerfilInputModel: DTO de entrada para completar perfil do cliente.
/// 
/// Este é o Passo 2 do onboarding:
/// 1. Registrar (ContaController.Registrar) → Cria IdentityUser
/// 2. Completar Perfil (ClientesController.CompletarPerfil) → Cria Cliente
/// 
/// Validações:
/// - Todos os campos obrigatórios
/// - CPF será validado pelo Domain (algoritmo)
/// - CEP será validado pelo Domain (8 dígitos)
/// 
/// Fluxo:
/// 1. Frontend envia dados via POST /api/clientes/completar-perfil
/// 2. ModelBinder deserializa
/// 3. Validações rodam
/// 4. Se válido: Controller chama IClienteService
/// 5. Service chama ViaCEP, cria Cliente, salva BD
/// 6. Retorna DTO de resposta
/// </summary>
public class CompletarPerfilInputModel
{
    [Required(ErrorMessage = "Nome completo é obrigatório")]
    [StringLength(150, ErrorMessage = "Nome não pode exceder 150 caracteres")]
    public required string NomeCompleto { get; set; }

    [Required(ErrorMessage = "CPF é obrigatório")]
    [RegularExpression(@"^\d{11}$|^\d{3}\.\d{3}\.\d{3}-\d{2}$",
        ErrorMessage = "CPF inválido (use formato 12345678900 ou 123.456.789-00)")]
    public required string Cpf { get; set; }

    [Required(ErrorMessage = "CEP é obrigatório")]
    [RegularExpression(@"^\d{8}$|^\d{5}-\d{3}$",
        ErrorMessage = "CEP inválido (use formato 12345678 ou 12345-678)")]
    public required string Cep { get; set; }

    [Required(ErrorMessage = "Número do endereço é obrigatório")]
    [StringLength(20, ErrorMessage = "Número não pode exceder 20 caracteres")]
    public required string NumeroEndereco { get; set; }
}
```

---

### PASSO 2: Criar ContaController (Registrar + Login)

📁 **Localização:** `src/NexusEcommerce.Usuario.API/Controllers/ContaController.cs`

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using NexusEcommerce.Usuario.API.Models;

namespace NexusEcommerce.Usuario.API.Controllers;

/// <summary>
/// ContaController: Endpoints de autenticação (Registrar, Login).
/// 
/// Responsabilidades:
/// - Registrar novo usuário (Identity)
/// - Validar credenciais e gerar JWT
/// 
/// NÃO é autorizado (sem [Authorize]):
/// - Qualquer pessoa pode registrar
/// - Qualquer pessoa pode fazer login
/// 
/// Injeção de Dependências (Primary Constructor):
/// - UserManager<IdentityUser>: Gerencia usuários (criar, validar, etc)
/// - IConfiguration: Lê appsettings (JWT Secret, Issuer, etc)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ContaController(
    UserManager<IdentityUser> userManager,
    IConfiguration config
) : ControllerBase
{
    /// <summary>
    /// Registrar: Cria novo usuário no Identity.
    /// 
    /// Fluxo:
    /// 1. Validar DTO (automático com [ApiController])
    /// 2. Criar IdentityUser
    /// 3. Hashe a senha automaticamente (Identity)
    /// 4. Persiste no banco
    /// 5. Retorna sucesso
    /// 
    /// Respostas:
    /// - 200 OK: Usuário criado com sucesso
    /// - 400 Bad Request: Validação falhou ou email já existe
    /// 
    /// Exemplo Request:
    /// POST /api/conta/registrar
    /// { "email": "joao@example.com", "senha": "SenhaForte123!" }
    /// 
    /// Exemplo Response:
    /// HTTP/1.1 200 OK
    /// { "Mensagem": "Conta criada com sucesso!..." }
    /// </summary>
    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarContaInputModel model)
    {
        // ✅ ModelState.IsValid é garantido aqui (validação automática)
        // Se chegou aqui, email e senha passaram nas validações

        // Criar novo usuário
        var user = new IdentityUser
        {
            UserName = model.Email,    // Username será o email
            Email = model.Email
        };

        // UserManager.CreateAsync:
        // - Valida requisitos de senha (maiúsculas, minúsculas, etc)
        // - Faz hash da senha com bcrypt
        // - Persiste no banco (AspNetUsers table)
        // - Retorna IdentityResult (sucesso ou erros)
        var result = await userManager.CreateAsync(user, model.Senha);

        if (!result.Succeeded)
        {
            // Erros como: email duplicado, senha fraca, etc
            return BadRequest(new
            {
                Erro = "Falha ao criar conta",
                Detalhes = result.Errors.Select(e => e.Description)
            });
        }

        // Usuário criado com sucesso!
        // Próximo passo: Cliente fará login e depois completará perfil
        return Ok(new
        {
            Mensagem = "Conta criada com sucesso! " +
                      "Faça login para completar seu perfil e começar a usar."
        });
    }

    /// <summary>
    /// Login: Valida credenciais e retorna JWT Token.
    /// 
    /// Fluxo:
    /// 1. Validar DTO
    /// 2. Encontrar usuário pelo email
    /// 3. Validar senha
    /// 4. Se válido: Gerar JWT com claims
    /// 5. Retornar token + data de expiração
    /// 
    /// Respostas:
    /// - 200 OK: { token, expiracao }
    /// - 401 Unauthorized: Email ou senha incorretos
    /// 
    /// Exemplo Request:
    /// POST /api/conta/login
    /// { "email": "joao@example.com", "senha": "SenhaForte123!" }
    /// 
    /// Exemplo Response:
    /// HTTP/1.1 200 OK
    /// {
    ///   "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    ///   "expiracao": "2024-01-15T14:30:00Z"
    /// }
    /// 
    /// O cliente armazena este token e o envia em próximas requisições:
    /// Authorization: Bearer {token}
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginInputModel model)
    {
        // Validação automática: email e senha presentes

        // 1️⃣ ENCONTRAR USUÁRIO
        // FindByEmailAsync retorna null se não encontrado
        var user = await userManager.FindByEmailAsync(model.Email);

        // 2️⃣ VALIDAR SENHA
        // CheckPasswordAsync compara senha entrada com hash armazenado
        // Retorna false se: usuário null OU senha incorreta
        if (user is null || !await userManager.CheckPasswordAsync(user, model.Senha))
        {
            // NÃO especificar se foi email ou senha que falhou (segurança)
            return Unauthorized(new
            {
                Erro = "Credenciais inválidas. Verifique seu email e senha."
            });
        }

        // 3️⃣ GERAR JWT
        // Claims = informações sobre o usuário no token
        var claims = new[]
        {
            // Sub (subject): ID do usuário
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),

            // NameIdentifier: ID do usuário (usado pelo [Authorize])
            // CRÍTICO: Este é o claim que extraímos depois em Controllers!
            new Claim(ClaimTypes.NameIdentifier, user.Id),

            // Email do usuário
            new Claim(ClaimTypes.Email, user.Email!),

            // JTI (JWT ID): Identificador único do token (para revogação futura)
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // 4️⃣ ASSINAR TOKEN
        // Chave simétrica: mesmo valor para assinar e validar
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(config["Jwt:Secret"]!)
        );

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // 5️⃣ CRIAR E ASSINAR JWT
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],           // Quem emitiu
            audience: config["Jwt:Audience"],       // Para quem é
            claims: claims,                          // Claims
            expires: DateTime.UtcNow.AddHours(2),   // Válido por 2 horas
            signingCredentials: credentials          // Assinado com chave
        );

        // 6️⃣ RETORNAR TOKEN
        return Ok(new
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiracao = token.ValidTo
        });
    }
}
```

---

### PASSO 3: Criar ClientesController (Endpoints Autenticados)

📁 **Localização:** `src/NexusEcommerce.Usuario.API/Controllers/ClientesController.cs`

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Usuario.API.Models;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Exceptions;

namespace NexusEcommerce.Usuario.API.Controllers;

/// <summary>
/// ClientesController: Endpoints de cliente (autenticados).
/// 
/// [Authorize]: OBRIGATÓRIO ter JWT válido para acessar qualquer endpoint aqui!
/// 
/// Responsabilidades:
/// - Completar perfil de cliente
/// - Recuperar dados do cliente
/// - Deletar conta, etc (futuros)
/// 
/// Segurança:
/// - [Authorize] valida JWT
/// - User.FindFirstValue extrai identityId DO TOKEN (nunca do JSON!)
/// - Impossível forjar outro usuário
/// 
/// Injeção (Primary Constructor):
/// - IClienteService: Camada de aplicação (orquestração)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]  // ← BLOQUEIA: Sem JWT válido, retorna 401!
public class ClientesController(IClienteService service) : ControllerBase
{
    /// <summary>
    /// CompletarPerfil: Completa o perfil do cliente autenticado.
    /// 
    /// Fluxo:
    /// 1. [Authorize] valida JWT
    /// 2. Extrai identityId do token (SEGURO!)
    /// 3. Valida dados de entrada
    /// 4. Chama IClienteService
    /// 5. Service consulta CEP, cria Cliente, salva BD
    /// 6. Retorna dados do cliente
    /// 
    /// Segurança (CRITICAL):
    /// ❌ NÃO fazer: var identityId = model.IdentityId;
    /// ✅ SIM fazer: var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    /// 
    /// O token foi assinado pelo servidor (JWT) e validado pelo middleware.
    /// Portanto, é IMPOSSÍVEL um atacante forjar outro usuário.
    /// 
    /// Respostas:
    /// - 200 OK: Perfil completado, retorna dados do cliente
    /// - 400 Bad Request: Validação falhou (CPF inválido, CEP não existe, etc)
    /// - 401 Unauthorized: Sem JWT ou JWT expirado
    /// - 409 Conflict: CPF já cadastrado
    /// 
    /// Exemplo Request:
    /// POST /api/clientes/completar-perfil
    /// Authorization: Bearer {JWT_TOKEN}
    /// {
    ///   "nomeCompleto": "João Silva",
    ///   "cpf": "12345678909",
    ///   "cep": "01310100",
    ///   "numeroEndereco": "1000"
    /// }
    /// 
    /// Exemplo Response:
    /// HTTP/1.1 200 OK
    /// {
    ///   "mensagem": "Perfil completado com sucesso!",
    ///   "dados": {
    ///     "id": "12345678-1234-1234-1234-123456789012",
    ///     "nomeCompleto": "João Silva",
    ///     "email": "joao@example.com",
    ///     "cpfFormatado": "123.456.789-09"
    ///   }
    /// }
    /// </summary>
    [HttpPost("completar-perfil")]
    public async Task<IActionResult> CompletarPerfil(
        [FromBody] CompletarPerfilInputModel model)
    {
        // ✅ ModelState.IsValid garantido (validação automática)

        // ═══════════════════════════════════════════════════════════════
        // 🔐 SEGURANÇA CRÍTICA: Extrai identityId do TOKEN (JWT)
        //    NUNCA do JSON! Isso garante que o usuário não pode forjar IDs
        // ═══════════════════════════════════════════════════════════════

        // User.FindFirstValue extrai um claim do token validado
        // ClaimTypes.NameIdentifier = o claim que colocamos no JWT (user.Id)
        var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var email = User.FindFirstValue(ClaimTypes.Email)!;

        // Criar DTO de aplicação (mapeando do Input Model)
        var dto = new CompletarPerfilDto(
            model.NomeCompleto,
            model.Cpf,
            model.Cep,
            model.NumeroEndereco
        );

        try
        {
            // Chamar serviço (Application Layer)
            // Service vai:
            // 1. Consultar ViaCEP
            // 2. Validar Domínio (CPF, CEP, Email)
            // 3. Criar entidade Cliente
            // 4. Salvar no BD
            // 5. Retornar DTO
            var result = await service.CriarClienteAsync(identityId, email, dto);

            // ✅ Sucesso
            return Ok(new
            {
                Mensagem = "Perfil completado com sucesso! " +
                          "Agora você está pronto para realizar compras.",
                Dados = result
            });
        }
        catch (DomainException ex)
        {
            // ❌ Erro de regra de negócio (CPF inválido, CEP inválido, etc)
            // DomainException = algo violou uma regra do Domínio
            // É responsabilidade do cliente corrigir → 400 Bad Request
            return BadRequest(new { Erro = ex.Message });
        }
        catch (ArgumentException ex)
        {
            // ❌ Erro de argumento (CEP não encontrado no ViaCEP)
            // Também erro do cliente → 400 Bad Request
            return BadRequest(new { Erro = ex.Message });
        }
        catch (DbUpdateException ex) when (
            ex.InnerException?.Message.Contains("IX_Clientes_Cpf_Unico") == true)
        {
            // ❌ Constraint de banco de dados violado (CPF duplicado)
            // Índice único em CPF foi violado
            // Retorna 409 Conflict (recurso conflita com estado existente)
            return Conflict(new
            {
                Erro = "Este CPF já está cadastrado em nossa base. " +
                      "Se você já tem uma conta, faça login."
            });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado (BD down, ViaCEP fora do ar, etc)
            // Registrar em logs (adicionar logging depois)
            // Retornar genérico ao cliente (segurança)
            return StatusCode(500, new
            {
                Erro = "Ocorreu um erro ao processar sua solicitação. " +
                      "Tente novamente mais tarde."
            });
        }
    }
}
```

---

## ✅ Resultado Esperado

### Fluxo Completo de Uso

```text
1️⃣ REGISTRAR
POST /api/conta/registrar
{
  "email": "joao@example.com",
  "senha": "SenhaForte123!"
}

RESPOSTA:
HTTP 200 OK
{ "Mensagem": "Conta criada com sucesso!..." }

2️⃣ LOGIN
POST /api/conta/login
{
  "email": "joao@example.com",
  "senha": "SenhaForte123!"
}

RESPOSTA:
HTTP 200 OK
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiracao": "2024-01-15T14:30:00Z"
}

3️⃣ COMPLETAR PERFIL (com Token)
POST /api/clientes/completar-perfil
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
{
  "nomeCompleto": "João Silva",
  "cpf": "12345678909",
  "cep": "01310100",
  "numeroEndereco": "1000"
}

RESPOSTA:
HTTP 200 OK
{
  "mensagem": "Perfil completado com sucesso!",
  "dados": {
    "id": "12345678-1234-1234-1234-123456789012",
    "nomeCompleto": "João Silva",
    "email": "joao@example.com",
    "cpfFormatado": "123.456.789-09"
  }
}
```

---

## 📝 Arquivo Completo (Pronto para Copiar)

### Estrutura de Pasta Necessária

```text
src/NexusEcommerce.Usuario.API/
├── Models/
│   └── InputModels.cs                    ← CRIAR
├── Controllers/
│   ├── ContaController.cs                ← CRIAR
│   └── ClientesController.cs             ← CRIAR
└── Program.cs                            ← MODIFICAR (próxima seção)
```

### 1. InputModels.cs

```csharp
using System.ComponentModel.DataAnnotations;

namespace NexusEcommerce.Usuario.API.Models;

public class RegistrarContaInputModel
{
    [Required(ErrorMessage = "E-mail é obrigatório")]
    [EmailAddress(ErrorMessage = "E-mail com formato inválido")]
    public required string Email { get; set; }

    [Required(ErrorMessage = "Senha é obrigatória")]
    [MinLength(8, ErrorMessage = "A senha deve ter no mínimo 8 caracteres")]
    public required string Senha { get; set; }
}

public class LoginInputModel
{
    [Required(ErrorMessage = "E-mail é obrigatório")]
    [EmailAddress(ErrorMessage = "E-mail com formato inválido")]
    public required string Email { get; set; }

    [Required(ErrorMessage = "Senha é obrigatória")]
    public required string Senha { get; set; }
}

public class CompletarPerfilInputModel
{
    [Required(ErrorMessage = "Nome completo é obrigatório")]
    [StringLength(150, ErrorMessage = "Nome não pode exceder 150 caracteres")]
    public required string NomeCompleto { get; set; }

    [Required(ErrorMessage = "CPF é obrigatório")]
    [RegularExpression(@"^\d{11}$|^\d{3}\.\d{3}\.\d{3}-\d{2}$",
        ErrorMessage = "CPF inválido")]
    public required string Cpf { get; set; }

    [Required(ErrorMessage = "CEP é obrigatório")]
    [RegularExpression(@"^\d{8}$|^\d{5}-\d{3}$",
        ErrorMessage = "CEP inválido")]
    public required string Cep { get; set; }

    [Required(ErrorMessage = "Número do endereço é obrigatório")]
    [StringLength(20, ErrorMessage = "Número não pode exceder 20 caracteres")]
    public required string NumeroEndereco { get; set; }
}
```

### 2. ContaController.cs

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using NexusEcommerce.Usuario.API.Models;

namespace NexusEcommerce.Usuario.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContaController(
    UserManager<IdentityUser> userManager,
    IConfiguration config
) : ControllerBase
{
    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarContaInputModel model)
    {
        var user = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email
        };

        var result = await userManager.CreateAsync(user, model.Senha);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                Erro = "Falha ao criar conta",
                Detalhes = result.Errors.Select(e => e.Description)
            });
        }

        return Ok(new
        {
            Mensagem = "Conta criada com sucesso! Faça login para continuar."
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginInputModel model)
    {
        var user = await userManager.FindByEmailAsync(model.Email);

        if (user is null || !await userManager.CheckPasswordAsync(user, model.Senha))
        {
            return Unauthorized(new
            {
                Erro = "Credenciais inválidas."
            });
        }

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(config["Jwt:Secret"]!)
        );

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return Ok(new
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Expiracao = token.ValidTo
        });
    }
}
```

### 3. ClientesController.cs

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Usuario.API.Models;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Exceptions;

namespace NexusEcommerce.Usuario.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ClientesController(IClienteService service) : ControllerBase
{
    [HttpPost("completar-perfil")]
    public async Task<IActionResult> CompletarPerfil(
        [FromBody] CompletarPerfilInputModel model)
    {
        var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var email = User.FindFirstValue(ClaimTypes.Email)!;

        var dto = new CompletarPerfilDto(
            model.NomeCompleto,
            model.Cpf,
            model.Cep,
            model.NumeroEndereco
        );

        try
        {
            var result = await service.CriarClienteAsync(identityId, email, dto);

            return Ok(new
            {
                Mensagem = "Perfil completado com sucesso!",
                Dados = result
            });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
        catch (DbUpdateException ex) when (
            ex.InnerException?.Message.Contains("IX_Clientes_Cpf_Unico") == true)
        {
            return Conflict(new
            {
                Erro = "Este CPF já está cadastrado."
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new
            {
                Erro = "Erro ao processar solicitação."
            });
        }
    }
}
```

---

## 🧪 Testes Unitários

### Testes para ContaController

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/API/Controllers/ContaControllerTests.cs`

```csharp
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using NexusEcommerce.Usuario.API.Controllers;
using NexusEcommerce.Usuario.API.Models;
using NSubstitute;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.API.Controllers;

public class ContaControllerTests
{
    [Fact]
    public async Task Registrar_ComDadosValidos_DeveRetornar200()
    {
        // Arrange
        var userManager = Substitute.For<UserManager<IdentityUser>>(
            Substitute.For<IUserStore<IdentityUser>>(),
            null, null, null, null, null, null, null, null
        );

        var config = Substitute.For<IConfiguration>();

        var controller = new ContaController(userManager, config);

        var model = new RegistrarContaInputModel
        {
            Email = "joao@example.com",
            Senha = "SenhaForte123!"
        };

        var identityResult = IdentityResult.Success;
        userManager.CreateAsync(Arg.Any<IdentityUser>(), Arg.Any<string>())
            .Returns(identityResult);

        // Act
        var result = await controller.Registrar(model);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task Login_ComCredenciaisValidas_DeveRetornarToken()
    {
        // Arrange
        var userManager = Substitute.For<UserManager<IdentityUser>>(
            Substitute.For<IUserStore<IdentityUser>>(),
            null, null, null, null, null, null, null, null
        );

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Jwt:Secret", "minha-chave-super-secreta-com-mais-de-32-caracteres!" },
                { "Jwt:Issuer", "NexusEcommerce" },
                { "Jwt:Audience", "NexusUsers" }
            })
            .Build();

        var controller = new ContaController(userManager, config);

        var user = new IdentityUser { Id = "user-123", Email = "joao@example.com" };
        userManager.FindByEmailAsync("joao@example.com").Returns(user);
        userManager.CheckPasswordAsync(user, "SenhaForte123!").Returns(true);

        var model = new LoginInputModel
        {
            Email = "joao@example.com",
            Senha = "SenhaForte123!"
        };

        // Act
        var result = await controller.Login(model);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task Login_ComCredenciaisInvalidas_DeveRetornar401()
    {
        // Arrange
        var userManager = Substitute.For<UserManager<IdentityUser>>(
            Substitute.For<IUserStore<IdentityUser>>(),
            null, null, null, null, null, null, null, null
        );

        var config = Substitute.For<IConfiguration>();

        var controller = new ContaController(userManager, config);

        userManager.FindByEmailAsync("joao@example.com").Returns(null as IdentityUser);

        var model = new LoginInputModel
        {
            Email = "joao@example.com",
            Senha = "SenhaErrada"
        };

        // Act
        var result = await controller.Login(model);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>();
    }
}
```

### Testes para ClientesController

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/API/Controllers/ClientesControllerTests.cs`

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NexusEcommerce.Usuario.API.Controllers;
using NexusEcommerce.Usuario.API.Models;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Exceptions;
using NSubstitute;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.API.Controllers;

public class ClientesControllerTests
{
    [Fact]
    public async Task CompletarPerfil_ComDadosValidos_DeveRetornar200()
    {
        // Arrange
        var service = Substitute.For<IClienteService>();

        var controller = new ClientesController(service);

        // Mock do User (claims do JWT)
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Email, "joao@example.com")
        };

        var identity = new ClaimsIdentity(claims);
        var principal = new ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };

        var clienteDto = new ClienteResponseDto(
            Guid.NewGuid(), "João Silva", "joao@example.com", "123.456.789-09"
        );

        service.CriarClienteAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CompletarPerfilDto>())
            .Returns(clienteDto);

        var model = new CompletarPerfilInputModel
        {
            NomeCompleto = "João Silva",
            Cpf = "12345678909",
            Cep = "01310100",
            NumeroEndereco = "1000"
        };

        // Act
        var result = await controller.CompletarPerfil(model);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task CompletarPerfil_ComCpfInvalido_DeveRetornar400()
    {
        // Arrange
        var service = Substitute.For<IClienteService>();

        var controller = new ClientesController(service);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Email, "joao@example.com")
        };

        var identity = new ClaimsIdentity(claims);
        var principal = new ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };

        service.CriarClienteAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CompletarPerfilDto>())
            .Throws(new DomainException("CPF inválido"));

        var model = new CompletarPerfilInputModel
        {
            NomeCompleto = "João Silva",
            Cpf = "12345678900", // ← CPF inválido
            Cep = "01310100",
            NumeroEndereco = "1000"
        };

        // Act
        var result = await controller.CompletarPerfil(model);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badResult = result as BadRequestObjectResult;
        badResult!.StatusCode.Should().Be(400);
    }
}
```

---

## 📋 Checklist de Implementação

- ✅ Pasta `Models/` criada
- ✅ Arquivo `Models/InputModels.cs` criado com:
  - ✅ RegistrarContaInputModel com [Required], [EmailAddress], [MinLength]
  - ✅ LoginInputModel com [Required], [EmailAddress]
  - ✅ CompletarPerfilInputModel com [Required], [RegularExpression]
  - ✅ XML documentation completa
- ✅ Pasta `Controllers/` criada
- ✅ Arquivo `Controllers/ContaController.cs` criado com:
  - ✅ Injeção de UserManager e IConfiguration
  - ✅ Método Registrar (POST /api/conta/registrar)
  - ✅ Método Login (POST /api/conta/login)
  - ✅ Geração de JWT com claims
  - ✅ Tratamento de erros
  - ✅ XML documentation
- ✅ Arquivo `Controllers/ClientesController.cs` criado com:
  - ✅ [Authorize] attribute
  - ✅ Injeção de IClienteService
  - ✅ Método CompletarPerfil
  - ✅ Extração segura de identityId do token
  - ✅ Tratamento de exceções (DomainException, DbUpdateException, etc)
  - ✅ XML documentation
- ✅ 5+ testes unitários (Controllers)
- ✅ Solução compila sem erros

---

## 🔧 Troubleshooting

### ❌ Erro: "The ModelState is invalid"

```text
Unable to validate ModelState for CompletarPerfilInputModel
```

**Solução:** Adicionar `[ApiController]` ao Controller:

```csharp
[ApiController]  // ← Adicionar isso!
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    // [ApiController] habilita validação automática
}
```

---

### ❌ Erro: "User is null when accessing JWT claims"

```text
System.NullReferenceException: Object reference not set
```

**Solução:** Garantir que [Authorize] está presente:

```csharp
// ✅ Correto
[Authorize]
[HttpPost]
public IActionResult MeuEndpoint()
{
    var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    // User não é null (validado pelo middleware)
}

// ❌ Errado
[HttpPost]
public IActionResult MeuEndpoint()
{
    var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    // User pode ser null!
}
```

---

### ❌ Erro: "JWT Secret not configured"

```text
The JWT Secret is not configured
```

**Solução:** Adicionar appsettings.json:

```json
{
  "Jwt": {
    "Secret": "sua-chave-super-secreta-com-mais-de-32-caracteres!",
    "Issuer": "NexusEcommerce",
    "Audience": "NexusUsers"
  }
}
```

---

### ❌ Erro: "401 Unauthorized on autenticado endpoint"

```text
Request returns 401 even with valid token
```

**Solução:** Verificar se `AddAuthentication` está em Program.cs (próximo passo):

```csharp
// Program.cs
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => { ... });
```

---

## 📊 Resumo

```text
PASSO 05: API - Controllers e Autenticação JWT
├─ ✅ InputModels.cs (3 DTOs com validação)
├─ ✅ ContaController.cs (Registrar + Login com JWT)
├─ ✅ ClientesController.cs (CompletarPerfil autenticado)
├─ ✅ 5+ testes unitários
├─ ✅ Segurança: Identidade extraída do token
├─ ✅ Endpoints prontos para consumo
└─ ✅ Tratamento de erros específicos

Tempo estimado: 25-35 minutos
Dificuldade: ⭐⭐⭐ (Avançada - JWT, segurança)
Benefício: API completa e segura
```

---

## 💡 Dicas Profissionais

1. **Nunca confie no ID vindo do JSON (CRÍTICO!)**
   ```csharp
   // ❌ INSEGURO
   var identityId = model.IdentityId;  // Atacante manda qualquer ID
   
   // ✅ SEGURO
   var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
   // Token foi assinado pelo servidor, impossível forjar
   ```

2. **Use [ApiController] para validação automática**
   ```csharp
   // ✅ Correto: Validação automática, 400 se inválido
   [ApiController]
   public class MyController : ControllerBase
   {
       [HttpPost]
       public IActionResult Post([FromBody] MyDto dto)
       {
           // ModelState.IsValid é garantido!
       }
   }
   ```

3. **Separe Input Models de Application DTOs**
   ```csharp
   // ✅ Correto: Dois tipos diferentes
   [HttpPost]
   public IActionResult Post([FromBody] CompletarPerfilInputModel input)
   {
       var dto = new CompletarPerfilDto(...);
       var result = await service.CriarClienteAsync(..., dto);
   }
   
   // ❌ Errado: Mesmo tipo em tudo
   [HttpPost]
   public IActionResult Post([FromBody] CompletarPerfilDto dto)
   {
       // DTOs de Application não devem ter [Required], [EmailAddress], etc
   }
   ```

4. **Gerencie JWT Secret em variáveis de ambiente**
   ```csharp
   // ✅ Correto: Segredo em secrets.json (desenvolvimento) ou env var (produção)
   var secret = config["Jwt:Secret"]!;  // Não está no código!
   
   // ❌ Errado: Secret hardcoded
   var secret = "meu-segredo-123";  // PERIGO: Está no git!
   ```

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 06: Program.cs - Dependency Injection Completo**

- Registrar DbContext com SQL Server
- Registrar UserManager e Identity
- Configurar JWT Bearer authentication
- Registrar IClienteService, IConsultaCepService
- Configurar HttpClient para ViaCEP
- Aplicar primeira migration

**AULA 01 - PASSO 07: Testes de Integração E2E**

- Teste de fluxo completo (Registrar → Login → CompletarPerfil)
- Teste de segurança (tentar acessar sem JWT)
- Teste de CEP inválido
- Teste de CPF duplicado

---

## 🎯 Conclusão

Você acabou de criar:

✅ **Controllers** - Endpoints HTTP bem estruturados
✅ **Autenticação** - Identity + JWT tokens
✅ **Autorização** - [Authorize] protegendo endpoints
✅ **Input Models** - Validação automática de DTOs
✅ **Segurança** - Identidade extraída do token (nunca do JSON!)
✅ **Tratamento de Erros** - Respostas HTTP apropriadas

Seu sistema agora está **pronto para ser consumido por um frontend**!

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 05 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 API completa! Próximo: Program.cs e Dependency Injection! 🚀**
