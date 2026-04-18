# 🎯 PASSO 23: Endpoints POST - Criar Cliente

## 🎯 Objetivo

Implementar o endpoint **POST /api/clientes** para criar um novo cliente. Este endpoint recebe `RegistrarClienteRequest`, valida dados, persiste no banco de dados e retorna `ClienteResponse` com status HTTP 201 Created.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        └── ClientesController.cs         ← MODIFICAR (adicionar PostAsync)
```

---

## 📚 Conceito

### Ciclo de Vida de POST /api/clientes

```text
1. Cliente HTTP envia:
   POST /api/clientes
   Content-Type: application/json
   
   {
     "email": "novo@example.com",
     "cpf": "123.456.789-00",
     "role": "Cliente"
   }

2. ASP.NET Core:
   → Deserializa JSON → RegistrarClienteRequest
   → Model Binding valida [Required], [EmailAddress], etc
   → Se inválido → 400 Bad Request

3. Controller:
   → Valida se está OK
   → Chama Service.CreateAsync(request)

4. Service:
   → Mapeia RegistrarClienteRequest → Cliente (entity)
   → Valida regras de negócio (duplicata email/cpf)
   → Lança NotFoundException se erro
   → Middleware captura → 409 Conflict

5. Repository:
   → Persiste Cliente no BD
   → _context.SaveChangesAsync()
   → BD retorna com ClienteId gerado

6. Service:
   → Mapeia Cliente → ClienteResponse
   → Retorna response

7. Controller:
   → Retorna 201 Created
   → Header Location: /api/clientes/{id}
   → Body: ClienteResponse

8. Cliente recebe:
   Response 201 Created
   Location: http://localhost:5000/api/clientes/12345678-...
   Body: { id, email, cpf, role, dataCriacao, dataUltimaAtualizacao }
```

### Status HTTP para POST

| Código | Situação | Exemplo |
|--------|----------|---------|
| **201 Created** | Cliente criado com sucesso | Email/CPF únicos, dados válidos |
| **400 Bad Request** | Dados inválidos | Email não é email, CPF < 11 dígitos |
| **409 Conflict** | Email ou CPF duplicado | Email já existe no BD |
| **500 Internal Error** | Erro servidor | Exceção não tratada |

---

## 🔍 Detalhes

### Header CreatedAtAction

```csharp
// ✅ Retorna 201 + Header Location
return CreatedAtAction(
    nameof(GetById),                    // Nome do método GET
    new { id = cliente.Id },            // Rota para recurso criado
    cliente                             // Body da resposta
);

// Resultado:
// HTTP/1.1 201 Created
// Location: /api/clientes/12345678-1234-1234-1234-123456789012
// Content-Type: application/json
//
// { "id": "...", "email": "...", ... }
```

### Fluxo de Validação

```text
1. DTO Validation (Data Annotations)
   ✅ Email [Required]
   ✅ Cpf [Required]
   ✅ Role [StringLength]
   → Se falha → 400 Bad Request

2. Service Validation (Regras de Negócio)
   ✅ Email não existe?
   ✅ CPF não existe?
   ✅ Email Value Object válido?
   ✅ CPF Value Object válido?
   → Se falha → 409 Conflict (DuplicateEmailException)

3. BD Validation (Constraints)
   ✅ Índices UNIQUE
   ✅ Foreign Keys
   → Se falha → Exceção BD
```

### Mapping RegistrarClienteRequest → Cliente

```csharp
// RegistrarClienteRequest (input)
{
  "email": "novo@example.com",
  "cpf": "123.456.789-00",
  "role": "Cliente"
}

// ↓ Service mapeia para Cliente (entity)
var cliente = Cliente.Criar(
    email: Email.Criar(request.Email),      // Value Object
    cpf: Cpf.Criar(request.Cpf),            // Value Object
    role: Enum.Parse<Role>(request.Role)    // Enum
);

// ↓ Repositório persiste
await _repository.AddAsync(cliente);

// ↓ Service mapeia para ClienteResponse
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "novo@example.com",
  "cpf": "123.456.789-00",
  "role": "Cliente",
  "dataCriacao": "2025-01-21T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T10:30:00Z"
}
```

---

## ✅ Resultado Esperado

### Exemplos de Requisição

#### ✅ Sucesso - Criar Cliente

```bash
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "joao.novo@example.com",
    "cpf": "111.222.333-44",
    "role": "Cliente"
  }'
```

Response 201 Created:

```json
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "joao.novo@example.com",
  "cpf": "111.222.333-44",
  "role": "Cliente",
  "dataCriacao": "2025-01-21T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T10:30:00Z"
}
```

Headers:

```text
HTTP/1.1 201 Created
Location: /api/clientes/12345678-1234-1234-1234-123456789012
Content-Type: application/json
```

#### ✅ Sucesso - Role Padrão (omitido)

```bash
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "maria@example.com",
    "cpf": "555.666.777-88"
  }'
```

Response 201:

```json
{
  "id": "87654321-4321-4321-4321-210987654321",
  "email": "maria@example.com",
  "cpf": "555.666.777-88",
  "role": "Cliente",  // ← Padrão aplicado
  "dataCriacao": "2025-01-21T10:35:00Z",
  "dataUltimaAtualizacao": "2025-01-21T10:35:00Z"
}
```

#### ❌ Erro - Email Vazio

```bash
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "cpf": "123.456.789-00"
  }'
```

Response 400 Bad Request:

```json
{
  "mensagem": "Email é obrigatório",
  "statusCode": 400
}
```

#### ❌ Erro - Email Inválido

```bash
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "email-sem-arroba",
    "cpf": "123.456.789-00"
  }'
```

Response 400 Bad Request:

```json
{
  "mensagem": "Email inválido",
  "statusCode": 400
}
```

#### ❌ Erro - Email Duplicado

```bash
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "joao@example.com",  // ← Já existe!
    "cpf": "999.888.777-66"
  }'
```

Response 409 Conflict:

```json
{
  "mensagem": "Email 'joao@example.com' já está registrado",
  "statusCode": 409
}
```

#### ❌ Erro - CPF Duplicado

```bash
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "novo@example.com",
    "cpf": "123.456.789-00"  // ← Já existe!
  }'
```

Response 409 Conflict:

```json
{
  "mensagem": "CPF '123.456.789-00' já está registrado",
  "statusCode": 409
}
```

---

## 📝 Modificação do Controlador

### Adicionar Método PostAsync

```csharp
/// <summary>
/// Cria um novo cliente
/// </summary>
/// <param name="request">Dados do cliente a criar</param>
/// <returns>201 Created com dados do cliente criado</returns>
/// <remarks>
/// Validações de entrada (DTO):
/// - Email: obrigatório, válido, máx 255 caracteres
/// - Cpf: obrigatório, 11-14 caracteres
/// - Role: opcional (padrão "Cliente")
/// 
/// Validações de negócio (Service):
/// - Email não pode existir (UNIQUE)
/// - CPF não pode existir (UNIQUE)
/// - Email e CPF devem ser válidos (Value Objects)
/// 
/// Sucesso: 201 Created + Location header
/// Erro validação: 400 Bad Request
/// Erro conflito: 409 Conflict
/// </remarks>
/// <response code="201">Cliente criado com sucesso</response>
/// <response code="400">Dados inválidos</response>
/// <response code="409">Email/CPF já existe</response>
/// <example>
/// POST /api/clientes
/// Content-Type: application/json
/// 
/// {
///   "email": "novo@example.com",
///   "cpf": "123.456.789-00",
///   "role": "Cliente"
/// }
/// 
/// Response 201 Created:
/// Location: /api/clientes/12345678-1234-1234-1234-123456789012
/// {
///   "id": "12345678-1234-1234-1234-123456789012",
///   "email": "novo@example.com",
///   "cpf": "123.456.789-00",
///   "role": "Cliente",
///   "dataCriacao": "2025-01-21T10:30:00Z",
///   "dataUltimaAtualizacao": "2025-01-21T10:30:00Z"
/// }
/// </example>
[HttpPost]
[ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status201Created)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status409Conflict)]
public async Task<ActionResult<ClienteResponse>> PostAsync(RegistrarClienteRequest request)
{
    // ✅ Validar request não nulo
    if (request == null)
        return BadRequest(new { mensagem = "Request não pode ser nulo" });

    try
    {
        // ✅ Chamar serviço (já valida duplicata, role, etc)
        var cliente = await _service.CreateAsync(request);

        // ✅ Retornar 201 Created com Location header
        return CreatedAtAction(nameof(GetById), new { id = cliente.Id }, cliente);
    }
    catch (DuplicateEmailException ex)
    {
        // Middleware capturará esta exceção
        throw;
    }
    catch (Exception ex)
    {
        // Middleware capturará esta exceção
        throw;
    }
}
```

---

## 📦 Interface IClienteService

Expandir interface com método de criação:

```csharp
public interface IClienteService
{
    // Existentes
    Task<ClienteResponse> GetByIdAsync(Guid id);
    Task<ClienteResponse> GetByEmailAsync(string email);
    Task<(IEnumerable<ClienteLista>, int)> GetAllAsync(int skip, int pageSize);
    Task<(IEnumerable<ClienteLista>, int)> GetFilteredAsync(
        string search = null,
        string role = null,
        int skip = 0,
        int pageSize = 20);

    // NOVO - Criar
    Task<ClienteResponse> CreateAsync(RegistrarClienteRequest request);

    // ... outros (Update, Delete) virão nos próximos passos ...
}
```

---

## 🧪 Teste Prático

### Via cURL

```bash
# 1. Criar cliente (sucesso)
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "teste@example.com",
    "cpf": "123.456.789-00",
    "role": "Cliente"
  }' \
  -v

# 2. Criar sem role (usa padrão)
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "teste2@example.com",
    "cpf": "111.222.333-44"
  }'

# 3. Criar com email duplicado (erro 409)
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "teste@example.com",
    "cpf": "999.888.777-66"
  }'

# 4. Criar sem email (erro 400)
curl -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "cpf": "123.456.789-00"
  }'
```

### Via Scalar/Swagger

1. Acessar <http://localhost:5000/scalar>
2. Procurar `POST /api/clientes`
3. Clicar "Try it out"
4. Preencher dados:
   ```json
   {
     "email": "novo@example.com",
     "cpf": "123.456.789-00",
     "role": "Cliente"
   }
   ```
5. Clique "Send"
6. Observe resposta 201 + Location header

---

## 💡 Por que?

1. **RESTful**: POST para criar, retorna 201 Created
2. **Location Header**: Cliente sabe onde encontrar recurso criado
3. **Validações em Camadas**: DTO (entrada), Service (negócio), BD (constraints)
4. **Tratamento de Erro**: Exceções mapeadas para status HTTP apropriados
5. **Padrão de Serialização**: JSON automático via ASP.NET Core

---

## 📋 Checklist de Implementação

- ✅ Método `PostAsync(RegistrarClienteRequest)` adicionado
- ✅ HTTP Verb: `[HttpPost]`
- ✅ Validação request não nulo
- ✅ Retorna 201 Created com CreatedAtAction
- ✅ Location header automático
- ✅ ProducesResponseType documentado (201, 400, 409)
- ✅ XML documentation completa com exemplo
- ✅ Exceções lançadas são capturadas pelo middleware
- ✅ ModelState validações automáticas (Data Annotations)

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (paginação)
✅ PASSO 21: GET /api/clientes/filtrados (filtros)
✅ PASSO 22: Validações Global
✅ PASSO 23: POST /api/clientes               (ESTE PASSO)
⏳ PASSO 24: PUT /api/clientes/{id}
⏳ PASSO 25: DELETE /api/clientes/{id}
⏳ PASSO 26: Endpoints Endereco
⏳ PASSO 27: Tratamento Avançado
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 24: PUT /api/clientes/{id}

Implementar atualização parcial de cliente com `AtualizarClienteRequest`.

### ➡️ PASSO 25: DELETE /api/clientes/{id}

Implementar soft delete de cliente.

### ➡️ PASSO 26: Endpoints para Endereco

GET/POST/PUT/DELETE para endereços de clientes.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 23 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 5 (Endpoints POST/PUT/DELETE): 1/5 arquivos ✅ (POST Create)
