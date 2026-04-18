# 🎯 PASSO 22: Validações e Tratamento Global de Exceções

## 🎯 Objetivo

Centralizar **validações de entrada** e **tratamento de exceções** em middleware e filtros globais. Eliminar duplicação de validação entre controladores, garantir respostas padronizadas para erros.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
├── Api/
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs    ← CRIAR (middleware global)
│   │
│   └── Filters/
│       └── ValidationFilter.cs               ← CRIAR (filtro de validação)
│
├── Application/
│   └── Exceptions/
│       ├── NotFoundException.cs               ← CRIAR (custom)
│       ├── DuplicateEmailException.cs         ← CRIAR (custom)
│       └── InvalidRoleException.cs            ← CRIAR (custom)
│
└── Program.cs                                  ← MODIFICAR (registrar middleware)
```

---

## 📚 Conceito

### Problema: Validação Espalhada

```text
❌ SEM centralização:

GET /api/clientes/{id}
  → Valida ID no controlador
  → Se inválido → BadRequest

POST /api/clientes
  → Valida Email, Cpf no DTO
  → Valida duplicata no Service
  → Se erro → Exception lançada
  → Controlador pega → 500 Internal Error ❌

PUT /api/clientes/{id}
  → Valida Email, Role no DTO
  → Se erro → Exception lançada
  → Sem tratamento → 500 Internal Error ❌

RESULTADO: Respostas inconsistentes, erros não capturados
```

### Solução: Centralização via Middleware

```text
✅ COM centralização:

Request
  ↓
ValidationFilter (valida Model)
  ↓
Controlador
  ↓
Exception lançada
  ↓
ExceptionHandlingMiddleware (captura)
  ↓
Transforma em response padronizado
  ↓
Response 400/409/500 consistente

RESULTADO: Tratamento uniforme, fácil manutenção
```

### Fluxo de Pipeline ASP.NET Core

```text
HTTP Request
    ↓
Exception Handling Middleware
    ↓
Validação de Modelo
    ↓
Controller Action
    ↓
Exception?
    ├─ Sim → Exception Middleware captura
    └─ Não → Response normal
    ↓
Exception Handling Middleware
    ↓
HTTP Response
    ↓
Cliente HTTP
```

---

## 🔍 Detalhes

### Custom Exceptions

```csharp
// 1. NotFoundException
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

// 2. DuplicateEmailException
public class DuplicateEmailException : Exception
{
    public DuplicateEmailException(string email)
        : base($"Email '{email}' já está registrado") { }
}

// 3. InvalidRoleException
public class InvalidRoleException : Exception
{
    public InvalidRoleException(string role)
        : base($"Role '{role}' é inválido") { }
}
```

### Middleware de Exceção Global

```csharp
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Exceção capturada: {ex.Message}");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = new { mensagem = "", erro = "", statusCode = 0 };

        switch (exception)
        {
            case NotFoundException ex:
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                response = new { mensagem = ex.Message, statusCode = 404 };
                break;

            case DuplicateEmailException ex:
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                response = new { mensagem = ex.Message, statusCode = 409 };
                break;

            case InvalidRoleException ex:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                response = new { mensagem = ex.Message, statusCode = 400 };
                break;

            default:
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                response = new { mensagem = "Erro interno do servidor", statusCode = 500 };
                break;
        }

        return context.Response.WriteAsJsonAsync(response);
    }
}
```

### Registrar Middleware em Program.cs

```csharp
// Program.cs
builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ✅ Registrar middleware ANTES de UseRouting
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();
app.UseRouting();
app.MapControllers();

app.Run();
```

---

## ✅ Resultado Esperado

### Respostas Padronizadas

#### ✅ Sucesso 200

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

#### ❌ Erro 400 (Validação)

```json
{
  "mensagem": "Email inválido",
  "statusCode": 400
}
```

#### ❌ Erro 404 (Não Encontrado)

```json
{
  "mensagem": "Cliente não encontrado",
  "statusCode": 404
}
```

#### ❌ Erro 409 (Conflito)

```json
{
  "mensagem": "Email 'joao@example.com' já está registrado",
  "statusCode": 409
}
```

#### ❌ Erro 500 (Internal)

```json
{
  "mensagem": "Erro interno do servidor",
  "statusCode": 500
}
```

---

## 📝 Arquivos Completos

### 1. ExceptionHandlingMiddleware.cs

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NexusEcommerce.Application.Exceptions;

namespace NexusEcommerce.Api.Middleware
{
    /// <summary>
    /// Middleware para tratamento global de exceções
    /// 
    /// Captura todas as exceções não tratadas e as transforma em respostas HTTP padrão.
    /// Deve ser registrado ANTES de UseRouting no pipeline.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        /// <summary>
        /// Construtor do middleware
        /// </summary>
        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Invoca o middleware
        /// </summary>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                // ✅ Passa para o próximo middleware/endpoint
                await _next(context);
            }
            catch (Exception ex)
            {
                // ❌ Captura exceção e trata
                _logger.LogError($"Exceção não tratada: {ex.GetType().Name} - {ex.Message}");
                await HandleExceptionAsync(context, ex);
            }
        }

        /// <summary>
        /// Mapeia exceção para resposta HTTP apropriada
        /// </summary>
        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            // ✅ Definir content type
            context.Response.ContentType = "application/json";

            // ✅ Objeto para resposta padrão
            var errorResponse = new
            {
                mensagem = "Erro interno do servidor",
                statusCode = StatusCodes.Status500InternalServerError
            };

            // ✅ Mapeamento de exceções
            switch (exception)
            {
                // 404 Not Found
                case NotFoundException nfe:
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    errorResponse = new
                    {
                        mensagem = nfe.Message,
                        statusCode = StatusCodes.Status404NotFound
                    };
                    break;

                // 409 Conflict (Email/CPF duplicado)
                case DuplicateEmailException dee:
                    context.Response.StatusCode = StatusCodes.Status409Conflict;
                    errorResponse = new
                    {
                        mensagem = dee.Message,
                        statusCode = StatusCodes.Status409Conflict
                    };
                    break;

                // 400 Bad Request (Role inválido)
                case InvalidRoleException ire:
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    errorResponse = new
                    {
                        mensagem = ire.Message,
                        statusCode = StatusCodes.Status400BadRequest
                    };
                    break;

                // 400 Bad Request (Validation genérica)
                case ArgumentException ae:
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    errorResponse = new
                    {
                        mensagem = ae.Message,
                        statusCode = StatusCodes.Status400BadRequest
                    };
                    break;

                // 500 Internal Server Error (padrão)
                default:
                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    errorResponse = new
                    {
                        mensagem = "Erro interno do servidor",
                        statusCode = StatusCodes.Status500InternalServerError
                    };
                    break;
            }

            // ✅ Escrever resposta JSON
            return context.Response.WriteAsJsonAsync(errorResponse);
        }
    }
}
```

### 2. NotFoundException.cs

```csharp
using System;

namespace NexusEcommerce.Application.Exceptions
{
    /// <summary>
    /// Exceção lançada quando um recurso não é encontrado
    /// Mapeada para HTTP 404 Not Found
    /// </summary>
    public class NotFoundException : Exception
    {
        /// <summary>
        /// Construtor com mensagem
        /// </summary>
        public NotFoundException(string message) : base(message)
        {
        }

        /// <summary>
        /// Construtor com tipo e ID
        /// </summary>
        public NotFoundException(string resourceName, Guid id)
            : base($"{resourceName} com ID '{id}' não encontrado")
        {
        }

        /// <summary>
        /// Construtor com tipo e identificador string
        /// </summary>
        public NotFoundException(string resourceName, string identifier)
            : base($"{resourceName} '{identifier}' não encontrado")
        {
        }
    }
}
```

### 3. DuplicateEmailException.cs

```csharp
using System;

namespace NexusEcommerce.Application.Exceptions
{
    /// <summary>
    /// Exceção lançada quando email já existe
    /// Mapeada para HTTP 409 Conflict
    /// </summary>
    public class DuplicateEmailException : Exception
    {
        /// <summary>
        /// Construtor com email
        /// </summary>
        public DuplicateEmailException(string email)
            : base($"Email '{email}' já está registrado")
        {
        }
    }
}
```

### 4. InvalidRoleException.cs

```csharp
using System;

namespace NexusEcommerce.Application.Exceptions
{
    /// <summary>
    /// Exceção lançada quando role é inválido
    /// Mapeada para HTTP 400 Bad Request
    /// </summary>
    public class InvalidRoleException : Exception
    {
        /// <summary>
        /// Construtor com role inválido
        /// </summary>
        public InvalidRoleException(string role)
            : base($"Role '{role}' é inválido. Use: Cliente, Gerente, Admin")
        {
        }
    }
}
```

### 5. Modificar Program.cs

```csharp
var builder = WebApplicationBuilder.CreateBuilder(args);

// Adicionar serviços
builder.Services
    .AddScoped<IClienteRepository, ClienteRepository>()
    .AddScoped<IEnderecoRepository, EnderecoRepository>()
    .AddScoped<IClienteService, ClienteService>()
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddSwaggerGen();

var app = builder.Build();

// Usar Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ✅ IMPORTANTE: Registrar middleware ANTES de UseRouting
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();
app.UseRouting();
app.MapControllers();

app.Run();
```

---

## 📦 Uso nos Services

```csharp
public async Task<ClienteResponse> GetByIdAsync(Guid id)
{
    if (id == Guid.Empty)
        throw new ArgumentException("ID não pode ser vazio", nameof(id));

    var cliente = await _repository.GetByIdAsync(id);

    // ✅ Lançar NotFoundException (será capturada pelo middleware)
    if (cliente == null)
        throw new NotFoundException("Cliente", id);

    return MapToResponse(cliente);
}

public async Task<ClienteResponse> CreateAsync(RegistrarClienteRequest request)
{
    // ✅ Validar duplicata
    if (await _repository.ExistsByEmailAsync(request.Email))
        throw new DuplicateEmailException(request.Email);

    // ... criar cliente ...
}

public async Task<ClienteResponse> UpdateAsync(Guid id, AtualizarClienteRequest request)
{
    if (!string.IsNullOrEmpty(request.Role))
    {
        // ✅ Validar role
        if (!Enum.TryParse<Role>(request.Role, ignoreCase: true, out _))
            throw new InvalidRoleException(request.Role);
    }

    // ... atualizar cliente ...
}
```

---

## 💡 Por que?

1. **DRY (Don't Repeat Yourself)**: Validação em um lugar, não espalhada
2. **Consistência**: Todas as respostas de erro seguem o mesmo formato
3. **Manutenibilidade**: Alterar tratamento de erro é fácil (apenas um arquivo)
4. **Logging Centralizado**: Todas as exceções são registradas
5. **Segurança**: Erro genérico em produção, detalhe em desenvolvimento

---

## 📋 Checklist de Implementação

- ✅ Custom exceptions criadas (NotFoundException, DuplicateEmailException, InvalidRoleException)
- ✅ ExceptionHandlingMiddleware criado
- ✅ Middleware registrado em Program.cs
- ✅ Mapeamento correto de exceções → status HTTP
- ✅ Respostas JSON padronizadas
- ✅ Logging de exceções
- ✅ Services lançam exceções apropriadas
- ✅ Controladores não precisam de try-catch duplicado

---

## 🧪 Teste Prático

### Via cURL

```bash
# 1. Erro 404 - Cliente não encontrado
curl -X GET "http://localhost:5000/api/clientes/99999999-9999-9999-9999-999999999999"
# Response: { "mensagem": "Cliente com ID '...' não encontrado", "statusCode": 404 }

# 2. Erro 409 - Email duplicado
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{"email":"joao@example.com","cpf":"123.456.789-00"}'
# Response: { "mensagem": "Email 'joao@example.com' já está registrado", "statusCode": 409 }

# 3. Erro 400 - Role inválido
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{"role":"SuperAdmin"}'
# Response: { "mensagem": "Role 'SuperAdmin' é inválido...", "statusCode": 400 }
```

---

## 📊 Endpoints BLOCO 4 - COMPLETO ✅

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (paginação)
✅ PASSO 21: GET /api/clientes/filtrados (filtros)
✅ PASSO 22: Validações e Tratamento Global (ESTE PASSO)

BLOCO 4 COMPLETO! 5/5 ✅
```

---

## 🔗 Próximos Passos

### ➡️ BLOCO 5: Endpoints POST/PUT/DELETE (PASSOS 23-27)

- PASSO 23: POST /api/clientes (criar cliente)
- PASSO 24: PUT /api/clientes/{id} (atualizar cliente)
- PASSO 25: DELETE /api/clientes/{id} (deletar cliente)
- PASSO 26: Endpoints para Endereco
- PASSO 27: Tratamento avançado

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 22 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 4 (Endpoints GET): 5/5 arquivos ✅ **COMPLETO!**

- GetById + GetByEmail + GetAll + GetFiltered + Validações Globais

**BLOCO 4 CONCLUÍDO COM SUCESSO! 🎉**
