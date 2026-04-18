# 🎯 PASSO 18: Endpoints GET - Controlador Básico

## 🎯 Objetivo

Criar o controlador `ClientesController` com o **primeiro endpoint GET** - buscar um cliente específico por ID. Este passo implementa a infraestrutura básica do controlador que será expandida nos passos seguintes.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        └── ClientesController.cs         ← CRIAR (controlador com GET/{id})
```

---

## 📚 Conceito

### Arquitetura de Endpoints

```text
Requisição HTTP
       ↓
ASP.NET Core Routing
       ↓
ClientesController
       ↓
[HttpGet("{id}")]  ← Método GetById
       ↓
IClienteService (injeção de dependência)
       ↓
IClienteRepository (acesso a dados)
       ↓
NexusDbContext
       ↓
SQL Server
       ↓
Response: ClienteResponse (JSON)
```

### Fluxo de GET /api/clientes/{id}

```text
1. Cliente HTTP:
   GET /api/clientes/12345678-1234-1234-1234-123456789012
   Accept: application/json

2. Routing (ASP.NET Core):
   GET /api/[controller] → ClientesController
   /{id} → Parametro "id" = GUID

3. Model Binding:
   Converte string para Guid

4. Método GetById(Guid id):
   ✅ Valida ID não-vazio
   ✅ Chama Service.GetByIdAsync(id)
   ✅ Service chama Repository.GetByIdAsync(id)
   ✅ Repository retorna Cliente ou null

5. Resposta:
   ✅ Se encontrado → 200 OK + ClienteResponse
   ❌ Se não encontrado → 404 Not Found

6. JSON Response:
   {
     "id": "12345678-1234-1234-1234-123456789012",
     "email": "joao@example.com",
     "cpf": "123.456.789-00",
     "role": "Cliente",
     "dataCriacao": "2025-01-15T10:30:00Z",
     "dataUltimaAtualizacao": "2025-01-15T10:30:00Z"
   }
```

### Status HTTP Esperados

| Código | Situação | Exemplo |
|--------|----------|---------|
| **200 OK** | Cliente encontrado | ID válido existe no BD |
| **400 Bad Request** | ID inválido | ID vazio, formato errado |
| **404 Not Found** | Cliente não existe | ID válido mas não no BD |
| **500 Internal Error** | Erro servidor | Exceção não tratada |

---

## 🔍 Detalhes

### Estrutura do Controlador

```csharp
[ApiController]
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    // Injeção de dependência do serviço
    private readonly IClienteService _service;

    public ClientesController(IClienteService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    // Métodos endpoint (adicionados progressivamente nos passos 18-22)
    [HttpGet("{id}")]
    public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
    {
        // ... implementação
    }
}
```

### Validações no Controlador

```csharp
// ✅ ID vazio?
if (id == Guid.Empty)
    return BadRequest("ID inválido");

// ✅ Cliente encontrado?
var cliente = await _service.GetByIdAsync(id);
if (cliente == null)
    return NotFound();

// ✅ Retornar sucesso
return Ok(cliente);
```

### ProducesResponseType (Documentação OpenAPI)

```csharp
[HttpGet("{id}")]
[ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
{
    // Attributes documentam automaticamente em Swagger/Scalar
}
```

---

## ✅ Resultado Esperado

### Exemplos de Requisição

#### ✅ Válida - ID Correto

```bash
curl -X GET "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Accept: application/json"
```

Response 200:

```json
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "joao@example.com",
  "cpf": "123.456.789-00",
  "role": "Cliente",
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-15T10:30:00Z"
}
```

#### ❌ Erro - ID Vazio

```bash
curl -X GET "http://localhost:5000/api/clientes/00000000-0000-0000-0000-000000000000" \
  -H "Accept: application/json"
```

Response 400:

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "ID inválido"
}
```

#### ❌ Erro - Não Encontrado

```bash
curl -X GET "http://localhost:5000/api/clientes/99999999-9999-9999-9999-999999999999" \
  -H "Accept: application/json"
```

Response 404:

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.4",
  "title": "Not Found",
  "status": 404
}
```

---

## 📝 Arquivo Completo

### ClientesController.cs

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NexusEcommerce.Application.DTOs;
using NexusEcommerce.Application.Interfaces;

namespace NexusEcommerce.Api.Controllers
{
    /// <summary>
    /// Controlador para operações com Clientes
    /// 
    /// Base Route: /api/clientes
    /// 
    /// Endpoints implementados:
    /// - GET /api/clientes/{id} - Obter cliente por ID
    /// - GET /api/clientes/email/{email} - Obter cliente por email
    /// - GET /api/clientes - Listar todos os clientes
    /// - GET /api/clientes?role={role} - Filtrar por role
    /// - POST /api/clientes - Criar novo cliente
    /// - PUT /api/clientes/{id} - Atualizar cliente
    /// - DELETE /api/clientes/{id} - Deletar cliente
    /// 
    /// Documentação OpenAPI disponível em /swagger
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ClientesController : ControllerBase
    {
        private readonly IClienteService _service;

        /// <summary>
        /// Construtor com injeção de dependência do serviço
        /// </summary>
        public ClientesController(IClienteService service)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
        }

        // ====================================================================
        // GET ENDPOINTS
        // ====================================================================

        /// <summary>
        /// Obtém um cliente específico por ID
        /// </summary>
        /// <param name="id">ID único do cliente (GUID)</param>
        /// <returns>Dados completos do cliente</returns>
        /// <remarks>
        /// Exemplo de requisição:
        /// 
        ///     GET /api/clientes/12345678-1234-1234-1234-123456789012
        /// 
        /// Validações:
        /// - ID não pode ser vazio (Guid.Empty é rejeitado)
        /// - ID deve ser GUID válido
        /// - Cliente deve existir e estar ativo (soft delete aplicado)
        /// </remarks>
        /// <response code="200">Cliente encontrado com sucesso</response>
        /// <response code="400">ID inválido ou vazio</response>
        /// <response code="404">Cliente não encontrado</response>
        /// <example>
        /// GET /api/clientes/12345678-1234-1234-1234-123456789012
        /// 
        /// Response 200 OK:
        /// {
        ///   "id": "12345678-1234-1234-1234-123456789012",
        ///   "email": "joao@example.com",
        ///   "cpf": "123.456.789-00",
        ///   "role": "Cliente",
        ///   "dataCriacao": "2025-01-15T10:30:00Z",
        ///   "dataUltimaAtualizacao": "2025-01-15T10:30:00Z"
        /// }
        /// </example>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
        {
            // ✅ Validar ID
            if (id == Guid.Empty)
                return BadRequest(new { mensagem = "ID não pode ser vazio" });

            try
            {
                // ✅ Chamar serviço
                var cliente = await _service.GetByIdAsync(id);

                // ✅ Verificar se encontrou
                if (cliente == null)
                    return NotFound(new { mensagem = "Cliente não encontrado" });

                // ✅ Retornar sucesso
                return Ok(cliente);
            }
            catch (Exception ex)
            {
                // ❌ Erro interno
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { mensagem = "Erro ao buscar cliente", erro = ex.Message });
            }
        }
    }
}
```

---

## 📦 Injeção de Dependência

### Registrar em Program.cs

```csharp
// Program.cs
builder.Services
    .AddScoped<IClienteRepository, ClienteRepository>()
    .AddScoped<IEnderecoRepository, EnderecoRepository>()
    .AddScoped<IClienteService, ClienteService>()
    .AddControllers();

// Adicionar Swagger (OpenAPI)
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Usar Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.MapControllers();

app.Run();
```

---

## 💡 Por que?

1. **Reutilização de Lógica**: Serviço encapsula validações e mapeamentos
2. **Injeção de Dependência**: Facilita testes com mocks
3. **Documentação Automática**: ProducesResponseType gera Swagger
4. **Tratamento de Erros**: Diferentes status HTTP para diferentes situações
5. **Validação**: ID vazio é rejeitado no controlador (camada de entrada)
6. **Escalabilidade**: Fácil adicionar novos endpoints ao controlador

---

## 🔗 Interface IClienteService

O controlador depende de `IClienteService`. Eis a interface esperada:

```csharp
public interface IClienteService
{
    Task<ClienteResponse> GetByIdAsync(Guid id);
    Task<ClienteResponse> GetByEmailAsync(string email);
    Task<IEnumerable<ClienteLista>> GetAllAsync();
    Task<IEnumerable<ClienteLista>> GetByRoleAsync(string role);
    Task<ClienteResponse> CreateAsync(RegistrarClienteRequest request);
    Task<ClienteResponse> UpdateAsync(Guid id, AtualizarClienteRequest request);
    Task DeleteAsync(Guid id);
}
```

**Implementação**: Será feita nos próximos passos

---

## 📋 Checklist de Implementação

- ✅ Controlador `ClientesController` criado
- ✅ Route: `[Route("api/[controller]")]` = `/api/clientes`
- ✅ Método `GetById(Guid id)` implementado
- ✅ Validação: ID não vazio
- ✅ Responses corretos: 200, 400, 404
- ✅ ProducesResponseType documentado
- ✅ XML documentation completa
- ✅ Try-catch com tratamento de erro 500
- ✅ Injeção de IClienteService via construtor
- ✅ Pronto para ser expandido nos próximos passos

---

## 🧪 Teste no Swagger/Scalar

1. **Iniciar aplicação**:
   ```bash
   dotnet run
   ```

2. **Acessar Swagger**:
   - Swagger: <http://localhost:5000/swagger>
   - Scalar (alternativa): <http://localhost:5000/scalar>

3. **Testar endpoint**:
   - Clique em `GET /api/clientes/{id}`
   - Informe um ID válido de cliente
   - Clique "Try it out"
   - Observe resposta 200 ou 404

---

## 📊 Progressão de Endpoints

```text
PASSO 18: ✅ GET /api/clientes/{id}              (ESTE PASSO)
PASSO 19: ⏳ GET /api/clientes/email/{email}      (Próximo)
PASSO 20: ⏳ GET /api/clientes                    (Próximo)
PASSO 21: ⏳ GET /api/clientes?role={role}       (Próximo)
PASSO 22: ⏳ Validações e Tratamento de Erros     (Próximo)
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 19: GET /api/clientes by Email

Adicionar método `GetByEmail` ao controlador para buscar cliente por email.

### ➡️ PASSO 20: GET /api/clientes - Listar Todos

Adicionar método `GetAll` para retornar lista de `ClienteLista`.

### ➡️ PASSO 21: GET com Filtros

Adicionar query parameters para filtrar por role, email, etc.

### ➡️ PASSO 22: Validações e Tratamento de Erros

Centralizar validações, criar exception handlers globais, etc.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 18 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 4 (Endpoints): 1/5 arquivos ✅ (ClientesController com GetById)
