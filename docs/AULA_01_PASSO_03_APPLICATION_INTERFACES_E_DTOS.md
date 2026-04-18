# 🎯 AULA 01 - PASSO 03: Camada Application - Interfaces e DTOs

## 👨‍🏫 Contexto do Instrutor

> *"A camada Application é o orquestrador. Ela não tem lógica de negócio (isso é Domain), não conhece banco de dados (isso é Infrastructure). Application coordena o fluxo, valida contra as regras do domínio e comunica com interfaces."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Implementar a **camada Application** com:

✅ DTOs (Data Transfer Objects) - Proteção contra over-posting<br />
✅ Interfaces (Contratos) - Define "O QUE" o sistema faz<br />
✅ Anti-Corruption Layer - Traduz APIs externas<br />
✅ Separação de responsabilidades - Request/Response<br />

Ao final deste passo, você terá:

✅ Arquivo `DTOs/ClienteDtos.cs` - ClienteResponseDto, CompletarPerfilDto, EnderecoDto<br />
✅ Arquivo `Interfaces/IClienteService.cs` - Contrato de orquestração<br />
✅ Arquivo `Interfaces/IConsultaCepService.cs` - Contrato de integração externa<br />
✅ Compreensão de por que DTOs protegem seu sistema<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ DTO (Data Transfer Object)

```text
PROBLEMA: Expor Entity diretamente na Web

┌────────────────────────┐
│ Cliente (Entity)       │
├────────────────────────┤
│ Id: Guid               │
│ IdentityId: string     │
│ NomeCompleto: string   │
│ Email: string          │
│ Cpf: Cpf (Value Obj)   │
│ Cep: string?           │
│ Logradouro: string?    │
│ ... (15+ propriedades) │
└────────────────────────┘
         ↓
    HTTP Response
         ↓
    JSON GIGANTE (todos os dados!)
    ❌ Inseguro: Exposição de dados internos
    ❌ Ineficiente: Payload desnecessário
    ❌ Frágil: Mudança na Entity quebra API


SOLUÇÃO: Usar DTO (transfer object)

┌────────────────────────┐
│ ClienteResponseDto     │
├────────────────────────┤
│ Id: Guid               │
│ NomeCompleto: string   │
│ Email: string          │
│ CpfFormatado: string   │
└────────────────────────┘ (apenas 4 campos!)
         ↓
    HTTP Response
         ↓
    JSON PEQUENO (só o necessário)
    ✅ Seguro: Só expõe o que decidimos
    ✅ Eficiente: Menos dados trafegando
    ✅ Robusto: Entity pode mudar sem quebrar API
```

**Tipos de DTOs:**

```text
REQUEST DTOs:
├─ CriarClienteRequest: O que o cliente ENVIA para criar
├─ AtualizarClienteRequest: O que o cliente ENVIA para atualizar
└─ CompletarPerfilDto: Dados específicos do onboarding

RESPONSE DTOs:
├─ ClienteResponseDto: O que a API DEVOLVE após criar
├─ ClienteListaDto: Resumo para listas
└─ EnderecoDto: Resposta de serviço externo
```

**Benefícios dos DTOs:**

```csharp
// ❌ SEM DTO: Perigo!
[HttpPost]
public async Task<IActionResult> Criar([FromBody] Cliente cliente)
{
    // 🔴 RISCO: Cliente pode enviar qualquer coisa!
    // POST { "Id": "admin-123", "IsAdmin": true }
    // Entity fica vulnerável!
}

// ✅ COM DTO: Seguro!
[HttpPost]
public async Task<IActionResult> Criar([FromBody] CriarClienteRequest request)
{
    // 🟢 SEGURO: Request especifica apenas 3 campos
    // POST { "NomeCompleto": "João", "Cpf": "123...", "Email": "..." }
    // Entity fica protegida!
}
```

---

### 2️⃣ Interfaces (Contratos de Negócio)

```text
ARQUITETURA SEM INTERFACES:

Application
    ↓ (depende concretamente de)
Infrastructure
    ↓ (que depende de)
Entity Framework
    ↓ (que depende de)
SQL Server

PROBLEMA: Se trocar SQL Server → PostgreSQL, quebra tudo!


ARQUITETURA COM INTERFACES (Inversão de Dependência):

Application
    ↓ (depende abstratamente de)
Interface IClienteService
    ↑ (implementada por)
Infrastructure.ClienteService
    ↓ (que depende de)
Entity Framework / SQL Server

BENEFÍCIO: Se trocar SQL Server → PostgreSQL, muda só Infrastructure!
Application não sabe a diferença!
```

**Fluxo de Chamada com Interfaces:**

```csharp
// API Layer (conhece interfaces)
public class ClientesController
{
    private readonly IClienteService _service;  // ← Interface (abstrato)
    
    public ClientesController(IClienteService service)
    {
        _service = service;  // ← Injeção de dependência
    }
}

// Program.cs (Dependency Injection)
builder.Services.AddScoped<IClienteService, ClienteService>();
// ↑ "Se pedirmos IClienteService, injetar a ClienteService"

// Infrastructure Layer (implementa interface)
public class ClienteService : IClienteService  // ← Implementa contrato
{
    private readonly IClienteRepository _repo;
    
    public async Task<ClienteResponseDto> CriarClienteAsync(...)
    {
        // Aqui sim conhece Repository, EF Core, BD, etc
    }
}
```

**Benefício: Testabilidade**

```csharp
// Teste: Sem interface
[Fact]
public async Task Criar_DeveFuncionar()
{
    var service = new ClienteService(new ClienteRepository(dbContext));
    // ❌ Precisa de BD real (lento, complexo)
}

// Teste: Com interface
[Fact]
public async Task Criar_DeveFuncionar()
{
    var mockService = Substitute.For<IClienteService>();
    mockService.CriarClienteAsync(...)
        .Returns(new ClienteResponseDto(...));
    
    var controller = new ClientesController(mockService);
    // ✅ Sem BD, sem SQL, super rápido!
}
```

---

### 3️⃣ Anti-Corruption Layer (ACL)

```text
SEU SISTEMA:                API EXTERNA:
┌─────────────────┐        ┌──────────────────┐
│ NexusEcommerce  │        │ ViaCEP (Externa) │
│                 │        │                  │
│ ClienteService  │ ─HTTP→ │ GET /cep/123...  │
│                 │        │                  │
│ EnderecoDto     │ ←JSON─ │ {                │
│                 │        │  "cep": "123",   │
└─────────────────┘        │  "logradouro":.. │
                           │  "uf": ...       │
                           │ }                │
                           └──────────────────┘

PROBLEMA: ViaCEP pode mudar a resposta a qualquer momento!

Se dependemos diretamente:
- ViaCEP volta com "cep" ao invés de "Cep"
- Nosso código quebra!
- Temos que consertar tudo!

SOLUÇÃO: Anti-Corruption Layer

        ┌────────────────────────┐
        │ IConsultaCepService    │
        │ (Nossa interface)      │
        └────────────────────────┘
                  ↑
                  │ (implementa)
        ┌────────────────────────┐
        │ ViaCepService          │
        │ (ACL - Tradutor)       │
        └────────────────────────┘
                  ↑
                  │ (chama)
        ┌────────────────────────┐
        │ HttpClient             │
        │ GET /cep/123...        │
        └────────────────────────┘
                  ↑
                  │
        ┌────────────────────────┐
        │ ViaCEP API (Externa)   │
        └────────────────────────┘

BENEFÍCIO:
- Se ViaCEP mudar, alteramos apenas ViaCepService
- Nossas classes (ClienteService, etc) não conhecem ViaCEP
- O sistema fica blindado contra mudanças externas!
```

---

### 4️⃣ Record Type para DTOs

```csharp
// ❌ ANTES (propriedades verbosas)
public class ClienteResponseDto
{
    public Guid Id { get; set; }
    public string NomeCompleto { get; set; }
    public string Email { get; set; }
    public string CpfFormatado { get; set; }
    
    public ClienteResponseDto(Guid id, string nomeCompleto, string email, string cpfFormatado)
    {
        Id = id;
        NomeCompleto = nomeCompleto;
        Email = email;
        CpfFormatado = cpfFormatado;
    }
}

// ✅ DEPOIS (record compacto)
public record ClienteResponseDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string CpfFormatado
);

// Automático:
// ✓ Construtor
// ✓ Properties (init)
// ✓ Equals
// ✓ ToString
// ✓ GetHashCode
```

---

## 🔍 Detalhes: Implementação Passo-a-Passo

### PASSO 1: Criar DTOs

📁 **Localização:** `src/NexusEcommerce.Usuario.Application/DTOs/ClienteDtos.cs`

```csharp
using System.Text.Json.Serialization;

namespace NexusEcommerce.Usuario.Application.DTOs;

/// <summary>
/// DTO Response: Dados do cliente para devolver ao cliente.
/// 
/// Contém apenas as informações "públicas" (não-sensíveis).
/// CPF é devolvido formatado (nunca raw em API public).
/// </summary>
public record ClienteResponseDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string CpfFormatado
);

/// <summary>
/// DTO Request: Dados para completar o perfil do cliente (Etapa 2).
/// 
/// Fluxo:
/// 1. Cliente se registra (email + senha via Identity)
/// 2. Cliente "completa perfil" (nome + CPF + endereço)
/// 
/// Validações:
/// - NomeCompleto não pode ser vazio
/// - Cpf será validado pelo Domain (DomainException se inválido)
/// - Cep será validado pelo Domain
/// - NumeroEndereco não pode ser vazio
/// </summary>
public record CompletarPerfilDto(
    string NomeCompleto,
    string Cpf,
    string Cep,
    string NumeroEndereco
);

/// <summary>
/// DTO: Resposta de serviço externo (ViaCEP API).
/// 
/// Remapping de campos (Anti-Corruption Layer):
/// API ViaCEP retorna em snake_case:
/// {
///   "cep": "01310-100",
///   "logradouro": "Avenida Paulista",
///   "bairro": "Bela Vista",
///   "localidade": "São Paulo",
///   "uf": "SP"
/// }
/// 
/// Este DTO faz o remapping para nossos padrões.
/// </summary>
public record EnderecoDto(
    string Cep,
    string Logradouro,
    string Bairro,
    string Localidade,
    string Uf
)
{
    /// <summary>
    /// Construtor vazio para deserialização JSON.
    /// </summary>
    public EnderecoDto() : this(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty) { }
}
```

**Por que separar em tipos diferentes?**

```csharp
// ❌ Errado: Um DTO para tudo
public record ClienteDto
{
    public Guid Id { get; init; }
    public string NomeCompleto { get; init; }
    public string Cpf { get; init; }
    public string Email { get; init; }
    public string Cep { get; init; }
}

// ✅ Correto: DTOs específicos por contexto
public record ClienteResponseDto(...);      // Response da API
public record CompletarPerfilDto(...);     // Request para completar
public record EnderecoDto(...);             // Response de API externa
```

---

### PASSO 2: Criar Interface IClienteService

📁 **Localização:** `src/NexusEcommerce.Usuario.Application/Interfaces/IClienteService.cs`

```csharp
using NexusEcommerce.Usuario.Application.DTOs;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// IClienteService: Contrato de orquestração para Cliente.
/// 
/// Responsabilidades (O QUE):
/// - Criar novo cliente (etapa 1: email + senha)
/// - Completar perfil do cliente (etapa 2: nome + CPF + endereço)
/// - Recuperar dados do cliente
/// 
/// NÃO sabe COMO (detalhes de Infrastructure):
/// - Não conhece banco de dados
/// - Não conhece Entity Framework
/// - Não conhece APIs externas
/// 
/// IMPLEMENTAÇÃO:
/// - Infrastructure/Services/ClienteService.cs
/// </summary>
public interface IClienteService
{
    /// <summary>
    /// Completa o perfil de um cliente recém-registrado.
    /// 
    /// Fluxo:
    /// 1. Validar dados contra regras do Domain
    /// 2. Buscar endereço via IConsultaCepService (ViaCEP)
    /// 3. Criar entidade Cliente (Domain)
    /// 4. Salvar em banco (Repository)
    /// 5. Retornar DTO (sem expor internals)
    /// 
    /// Regras de Negócio:
    /// - IdentityId deve ser válido (de Identity)
    /// - Email deve ser único
    /// - CPF deve ser válido (algoritmo)
    /// - CEP deve ter 8+ dígitos
    /// - Se CEP inválido, tenta sem dados de endereço (graceful)
    /// 
    /// Erros:
    /// - DomainException: Violação de regra (400 Bad Request)
    /// - NotFoundException: Cliente não encontrado (404)
    /// - ExternalApiException: ViaCEP fora do ar (503)
    /// </summary>
    /// <param name="identityId">ID do usuário no Identity</param>
    /// <param name="email">Email do usuário (já validado pelo Identity)</param>
    /// <param name="dto">Dados para completar perfil</param>
    /// <returns>DTO com dados do cliente criado</returns>
    /// <exception cref="DomainException">Regra violada</exception>
    Task<ClienteResponseDto> CriarClienteAsync(
        string identityId,
        string email,
        CompletarPerfilDto dto);
}
```

**Por que essa interface?**

- Define "O QUE" fazer (não "COMO")
- Permite testes com Mock
- Permite múltiplas implementações (SQL Server, PostgreSQL, etc)

---

### PASSO 3: Criar Interface IConsultaCepService (ACL)

📁 **Localização:** `src/NexusEcommerce.Usuario.Application/Interfaces/IConsultaCepService.cs`

```csharp
using NexusEcommerce.Usuario.Application.DTOs;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// IConsultaCepService: Anti-Corruption Layer (ACL) para API de CEP.
/// 
/// Esta interface TRADUZ a API externa (ViaCEP) para nossa linguagem.
/// 
/// Benefícios:
/// - Se ViaCEP mudar, altera apenas ViaCepService
/// - ClienteService não muda (desacoplado)
/// - Fácil de testar com Mock
/// - Fácil de trocar para outra API de CEP
/// 
/// Implementação: Infrastructure/ExternalServices/ViaCepService.cs
/// 
/// Fluxo Típico:
/// ClienteService
///     ↓
/// IConsultaCepService (interface - nosso contrato)
///     ↑
/// ViaCepService (implementação - detalhe técnico)
///     ↓
/// HttpClient.GetAsync("https://viacep.com.br/ws/...")
///     ↓
/// ViaCEP API Externa
/// </summary>
public interface IConsultaCepService
{
    /// <summary>
    /// Busca dados de endereço por CEP via API externa.
    /// 
    /// Comportamento:
    /// - CEP pode estar formatado ("01310-100") ou não ("01310100")
    /// - Retorna null se CEP não encontrado (não lança exception!)
    /// - Lança ExternalApiException se API indisponível
    /// 
    /// Exemplo de Uso:
    /// var endereco = await _cepService.BuscarEnderecoPorCepAsync("01310100");
    /// if (endereco == null)
    ///     // CEP não existe, aplicação trata gracefully
    /// else
    ///     // Preenchemos campos: Rua, Bairro, Cidade, Estado
    /// 
    /// Cache:
    /// - ViaCepService deve cachear respostas (24h)
    /// - Se mesma requisição volta, vem do cache
    /// </summary>
    /// <param name="cep">CEP com ou sem formatação</param>
    /// <returns>Endereço encontrado ou null se não existe</returns>
    /// <exception cref="ExternalApiException">API indisponível</exception>
    Task<EnderecoDto?> BuscarEnderecoPorCepAsync(string cep);
}
```

---

## ✅ Resultado Esperado

### Usando DTOs em Request/Response

```csharp
// CLIENT SIDE (Frontend)
POST /api/clientes/completar-perfil
Content-Type: application/json

{
  "nomeCompleto": "João Silva",
  "cpf": "123.456.789-09",
  "cep": "01310-100",
  "numeroEndereco": "1000"
}

// SERVER SIDE (API)
// Deserializa para CompletarPerfilDto
var request = JsonSerializer.Deserialize<CompletarPerfilDto>(json);

// Valida contra regras do Domain
var cliente = new Cliente(identityId, request.NomeCompleto, 
                          request.Cpf, email);

// Salva e retorna DTO
return new ClienteResponseDto(
    cliente.Id,
    cliente.NomeCompleto,
    cliente.Email,
    cliente.Cpf.ObterFormatado()
);

// CLIENT SIDE (Resposta)
HTTP 201 Created
Location: /api/clientes/{id}

{
  "id": "12345678-1234-1234-1234-123456789012",
  "nomeCompleto": "João Silva",
  "email": "joao@example.com",
  "cpfFormatado": "123.456.789-09"
}

✅ Apenas 4 campos! CPF está formatado. Nenhum dado sensível exposto!
```

### Usando Interfaces em Testes

```csharp
// TESTE: Sem conhecer implementação de IClienteService
[Fact]
public async Task CompletarPerfil_ComDadosValidos_DeveFuncionar()
{
    // Arrange: Mock da interface
    var mockService = Substitute.For<IClienteService>();
    mockService.CriarClienteAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CompletarPerfilDto>())
        .Returns(new ClienteResponseDto(
            Guid.NewGuid(),
            "João Silva",
            "joao@example.com",
            "123.456.789-09"
        ));
    
    var controller = new ClientesController(mockService);
    
    // Act
    var result = await controller.CompletarPerfilAsync(
        new CompletarPerfilDto("João", "12345678909", "01310100", "1000")
    );
    
    // Assert: Não usamos BD, não usamos ViaCEP, super rápido!
    Assert.NotNull(result);
}
```

---

## 📝 Arquivo Completo (Pronto para Copiar)

### Estrutura de Pasta Necessária

```text
src/NexusEcommerce.Usuario.Application/
├── DTOs/
│   └── ClienteDtos.cs                    ← CRIAR
├── Interfaces/
│   ├── IClienteService.cs                ← CRIAR
│   └── IConsultaCepService.cs            ← CRIAR
└── (Services serão criados depois)
```

### 1. ClienteDtos.cs

```csharp
using System.Text.Json.Serialization;

namespace NexusEcommerce.Usuario.Application.DTOs;

/// <summary>
/// DTO Response: Dados do cliente para devolver ao cliente.
/// Contém apenas as informações "públicas" (não-sensíveis).
/// CPF é devolvido formatado (nunca raw em API public).
/// </summary>
public record ClienteResponseDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string CpfFormatado
);

/// <summary>
/// DTO Request: Dados para completar o perfil do cliente (Etapa 2).
/// 
/// Fluxo:
/// 1. Cliente se registra (email + senha via Identity)
/// 2. Cliente "completa perfil" (nome + CPF + endereço)
/// 
/// Validações:
/// - NomeCompleto não pode ser vazio
/// - Cpf será validado pelo Domain (DomainException se inválido)
/// - Cep será validado pelo Domain
/// - NumeroEndereco não pode ser vazio
/// </summary>
public record CompletarPerfilDto(
    string NomeCompleto,
    string Cpf,
    string Cep,
    string NumeroEndereco
);

/// <summary>
/// DTO: Resposta de serviço externo (ViaCEP API).
/// 
/// Remapping de campos (Anti-Corruption Layer):
/// API ViaCEP retorna em snake_case, este DTO remapeia.
/// </summary>
public record EnderecoDto(
    string Cep,
    string Logradouro,
    string Bairro,
    string Localidade,
    string Uf
)
{
    /// <summary>
    /// Construtor vazio para deserialização JSON.
    /// </summary>
    public EnderecoDto() : this(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty) { }
}
```

### 2. IClienteService.cs

```csharp
using NexusEcommerce.Usuario.Application.DTOs;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// IClienteService: Contrato de orquestração para Cliente.
/// 
/// Responsabilidades (O QUE):
/// - Criar novo cliente (etapa 1: email + senha)
/// - Completar perfil do cliente (etapa 2: nome + CPF + endereço)
/// - Recuperar dados do cliente
/// 
/// NÃO sabe COMO (detalhes de Infrastructure).
/// </summary>
public interface IClienteService
{
    /// <summary>
    /// Completa o perfil de um cliente recém-registrado.
    /// 
    /// Fluxo:
    /// 1. Validar dados contra regras do Domain
    /// 2. Buscar endereço via IConsultaCepService (ViaCEP)
    /// 3. Criar entidade Cliente (Domain)
    /// 4. Salvar em banco (Repository)
    /// 5. Retornar DTO (sem expor internals)
    /// 
    /// Regras de Negócio:
    /// - IdentityId deve ser válido (de Identity)
    /// - Email deve ser único
    /// - CPF deve ser válido (algoritmo)
    /// - CEP deve ter 8+ dígitos
    /// - Se CEP inválido, tenta sem dados de endereço (graceful)
    /// </summary>
    Task<ClienteResponseDto> CriarClienteAsync(
        string identityId,
        string email,
        CompletarPerfilDto dto);
}
```

### 3. IConsultaCepService.cs

```csharp
using NexusEcommerce.Usuario.Application.DTOs;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// IConsultaCepService: Anti-Corruption Layer (ACL) para API de CEP.
/// 
/// Esta interface TRADUZ a API externa (ViaCEP) para nossa linguagem.
/// 
/// Benefícios:
/// - Se ViaCEP mudar, altera apenas ViaCepService
/// - ClienteService não muda (desacoplado)
/// - Fácil de testar com Mock
/// - Fácil de trocar para outra API de CEP
/// </summary>
public interface IConsultaCepService
{
    /// <summary>
    /// Busca dados de endereço por CEP via API externa.
    /// 
    /// Comportamento:
    /// - CEP pode estar formatado ("01310-100") ou não ("01310100")
    /// - Retorna null se CEP não encontrado (não lança exception!)
    /// - Lança ExternalApiException se API indisponível
    /// </summary>
    Task<EnderecoDto?> BuscarEnderecoPorCepAsync(string cep);
}
```

---

## 📋 Checklist de Implementação

- ✅ Pasta `DTOs/` criada
- ✅ Arquivo `DTOs/ClienteDtos.cs` criado com:
  - ✅ `ClienteResponseDto` (record)
  - ✅ `CompletarPerfilDto` (record)
  - ✅ `EnderecoDto` (record com construtor vazio)
  - ✅ XML documentation completa
- ✅ Pasta `Interfaces/` criada
- ✅ Arquivo `Interfaces/IClienteService.cs` criado com:
  - ✅ Método `CriarClienteAsync`
  - ✅ XML documentation detalhada
  - ✅ Documentação de responsabilidades
- ✅ Arquivo `Interfaces/IConsultaCepService.cs` criado com:
  - ✅ Método `BuscarEnderecoPorCepAsync`
  - ✅ XML documentation de ACL
  - ✅ Documentação de comportamento
- ✅ Solução compila sem erros

---

## 🧪 Testes Unitários

### Testes para DTOs (Serialização)

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/Application/DTOs/ClienteDtosTests.cs`

```csharp
using NexusEcommerce.Usuario.Application.DTOs;
using System.Text.Json;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.Application.DTOs;

public class ClienteDtosTests
{
    [Fact]
    public void ClienteResponseDto_Serializar_DeveGerarJsonValido()
    {
        // Arrange
        var dto = new ClienteResponseDto(
            Id: Guid.NewGuid(),
            NomeCompleto: "João Silva",
            Email: "joao@example.com",
            CpfFormatado: "123.456.789-09"
        );

        // Act
        var json = JsonSerializer.Serialize(dto);

        // Assert
        json.Should().Contain("\"id\"");
        json.Should().Contain("\"nomeCompleto\"");
        json.Should().Contain("\"email\"");
        json.Should().Contain("\"cpfFormatado\"");
    }

    [Fact]
    public void CompletarPerfilDto_Desserializar_DeveFuncionar()
    {
        // Arrange
        var json = """
        {
            "nomeCompleto": "João Silva",
            "cpf": "12345678909",
            "cep": "01310100",
            "numeroEndereco": "1000"
        }
        """;

        // Act
        var dto = JsonSerializer.Deserialize<CompletarPerfilDto>(json);

        // Assert
        dto.Should().NotBeNull();
        dto!.NomeCompleto.Should().Be("João Silva");
        dto.Cpf.Should().Be("12345678909");
        dto.Cep.Should().Be("01310100");
        dto.NumeroEndereco.Should().Be("1000");
    }

    [Fact]
    public void EnderecoDto_ComJsonDaViacep_DeveDesserializar()
    {
        // Arrange: JSON exatamente como ViaCEP retorna (snake_case)
        var json = """
        {
            "cep": "01310-100",
            "logradouro": "Avenida Paulista",
            "bairro": "Bela Vista",
            "localidade": "São Paulo",
            "uf": "SP"
        }
        """;

        // Act
        var dto = JsonSerializer.Deserialize<EnderecoDto>(json);

        // Assert
        dto.Should().NotBeNull();
        dto!.Cep.Should().Be("01310-100");
        dto.Logradouro.Should().Be("Avenida Paulista");
    }
}
```

### Testes para Interfaces (Mock)

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/Application/Interfaces/InterfaceTests.cs`

```csharp
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NSubstitute;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.Application.Interfaces;

public class InterfaceTests
{
    [Fact]
    public async Task IClienteService_Mock_DeveFuncionar()
    {
        // Arrange: Criar Mock da interface
        var mockService = Substitute.For<IClienteService>();
        var responseEsperada = new ClienteResponseDto(
            Guid.NewGuid(),
            "João Silva",
            "joao@example.com",
            "123.456.789-09"
        );

        mockService.CriarClienteAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CompletarPerfilDto>()
        ).Returns(responseEsperada);

        // Act
        var resultado = await mockService.CriarClienteAsync(
            "user-123",
            "joao@example.com",
            new CompletarPerfilDto("João", "12345678909", "01310100", "1000")
        );

        // Assert
        resultado.Should().Be(responseEsperada);
        resultado.NomeCompleto.Should().Be("João Silva");
    }

    [Fact]
    public async Task IConsultaCepService_Mock_DeveFuncionar()
    {
        // Arrange: Criar Mock da interface
        var mockCepService = Substitute.For<IConsultaCepService>();
        var enderecoEsperado = new EnderecoDto(
            "01310-100",
            "Avenida Paulista",
            "Bela Vista",
            "São Paulo",
            "SP"
        );

        mockCepService.BuscarEnderecoPorCepAsync("01310100")
            .Returns(enderecoEsperado);

        // Act
        var resultado = await mockCepService.BuscarEnderecoPorCepAsync("01310100");

        // Assert
        resultado.Should().NotBeNull();
        resultado.Should().Be(enderecoEsperado);
        resultado!.Localidade.Should().Be("São Paulo");
    }

    [Fact]
    public async Task IConsultaCepService_CepNaoEncontrado_DeveRetornarNull()
    {
        // Arrange
        var mockCepService = Substitute.For<IConsultaCepService>();
        mockCepService.BuscarEnderecoPorCepAsync(Arg.Any<string>())
            .Returns(null as EnderecoDto);

        // Act
        var resultado = await mockCepService.BuscarEnderecoPorCepAsync("00000000");

        // Assert
        resultado.Should().BeNull();
    }
}
```

---

## 🧪 Executar Testes

```powershell
# Rodar todos os testes
dotnet test

# Rodar apenas testes de Application
dotnet test tests/NexusEcommerce.Usuario.Tests.Unit/Application/

# Rodar com detalhes
dotnet test --logger "console;verbosity=detailed"
```

---

## 🔧 Troubleshooting

### ❌ Erro: "Cannot resolve EnderecoDto constructor"

```text
'EnderecoDto' does not contain a constructor that takes 0 arguments
```

**Solução:** Adicionar construtor vazio ao EnderecoDto:

```csharp
public record EnderecoDto(...)
{
    public EnderecoDto() : this(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty) { }
}
```

---

### ❌ Erro: "Property 'nomeCompleto' cannot be found"

```text
JSON property 'nomeCompleto' not found on type 'CompletarPerfilDto'
```

**Problema:** JSON está em camelCase mas C# espera PascalCase

**Solução:** Adicionar atributo de serialização:

```csharp
public record CompletarPerfilDto(
    [property: JsonPropertyName("nomeCompleto")] string NomeCompleto,
    [property: JsonPropertyName("cpf")] string Cpf,
    [property: JsonPropertyName("cep")] string Cep,
    [property: JsonPropertyName("numeroEndereco")] string NumeroEndereco
);
```

---

### ❌ Erro: "Cannot use 'IClienteService' as a service"

```text
Unable to resolve service for type 'IClienteService'
```

**Solução:** Registrar interface no DI (será feito em PASSO 04):

```csharp
// Program.cs
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IConsultaCepService, ViaCepService>();
```

---

## 📊 Resumo

```text
PASSO 03: Application - Interfaces e DTOs
├─ ✅ ClienteDtos.cs (3 records)
│   ├─ ClienteResponseDto
│   ├─ CompletarPerfilDto
│   └─ EnderecoDto
├─ ✅ IClienteService.cs (interface)
├─ ✅ IConsultaCepService.cs (interface ACL)
├─ ✅ 5 testes unitários
├─ ✅ Desacoplamento completo
├─ ✅ Pronto para mocks em testes
└─ ✅ ACL para proteção de APIs externas

Tempo estimado: 20-30 minutos
Dificuldade: ⭐⭐ (Moderada - conceitos novos)
Benefício: Desacoplamento máximo + Testabilidade
```

---

## 💡 Dicas Profissionais

1. **DTOs sempre em Response e Request separados**
   ```csharp
   // ✅ Correto
   public record CriarClienteRequest(...);     // Input
   public record ClienteResponseDto(...);      // Output
   
   // ❌ Errado
   public record ClienteDto(...);  // Tenta ser tudo
   ```

2. **Interfaces nunca conheçam implementação**
   ```csharp
   // ✅ Correto: Interface abstrata
   Task<EnderecoDto?> BuscarEnderecoPorCepAsync(string cep);
   
   // ❌ Errado: Expõe implementação
   HttpClient GetHttpClient();
   EntityFrameworkCore GetDbContext();
   ```

3. **Record para DTOs (imutável e conciso)**
   ```csharp
   // ✅ Correto: 1 linha!
   public record ClienteResponseDto(Guid Id, string Nome);
   
   // ❌ Errado: 10 linhas
   public class ClienteResponseDto
   {
       public Guid Id { get; set; }
       public string Nome { get; set; }
       public ClienteResponseDto(Guid id, string nome) { ... }
   }
   ```

4. **ACL traduz APIs externas**
   ```csharp
   // ✅ Correto: Escondemos detalhes do ViaCEP
   Task<EnderecoDto?> BuscarEnderecoPorCepAsync(string cep);
   
   // ❌ Errado: Expõe que usamos ViaCEP
   Task<ViaCepResponseDto?> BuscarViacepAsync(string cep);
   ```

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 04: Camada Infrastructure - DbContext e Configurations**

- Criar `ApplicationDbContext` (IdentityDbContext)
- Criar `Configurations/ClienteConfiguration`
- Mapear Value Object Cpf para coluna SQL
- Criar Repositories
- Criar primeira Migration

**AULA 01 - PASSO 05: Camada Infrastructure - Services**

- Implementar `ClienteService` (IClienteService)
- Implementar `ViaCepService` (IConsultaCepService)
- Orquestração com Repositories
- Tratamento de exceções

---

## 🎯 Conclusão

Você acabou de criar:

✅ **DTOs** - Proteção contra over-posting<br />
✅ **Interfaces** - Desacoplamento e testabilidade<br />
✅ **ACL** - Blindagem contra APIs externas<br />
✅ **Record Types** - Código conciso e imutável<br />

Seu sistema agora está **pronto para ser testado com Mocks** e **desacoplado de detalhes técnicos**!

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 03 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 Interfaces e DTOs prontos! Próximo: Infrastructure com DbContext! 🚀**
