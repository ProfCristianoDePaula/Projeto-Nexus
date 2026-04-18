# 🎯 PASSO 24: Endpoints PUT - Atualizar Cliente

## 🎯 Objetivo

Implementar o endpoint **PUT /api/clientes/{id}** para atualizar um cliente existente. Este endpoint recebe `AtualizarClienteRequest` (todos os campos opcionais), valida dados, persiste mudanças e retorna `ClienteResponse` com status HTTP 200 OK.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        └── ClientesController.cs         ← MODIFICAR (adicionar PutAsync)
```

---

## 📚 Conceito

### PUT vs PATCH

```text
❌ PATCH (Atualização Parcial):
   PUT /api/clientes/{id}
   { "role": "Gerente" }
   → Apenas role é alterado
   → Email mantém valor anterior
   ← Menos comum em APIs simples

✅ PUT (Atualização com Validação):
   PUT /api/clientes/{id}
   { "email": "novo@example.com", "role": "Gerente" }
   → Apenas campos fornecidos são alterados
   → Campos não fornecidos mantêm valores anteriores
   ← Mais prático e comum

Neste projeto usaremos PUT com campos opcionais
```

### Ciclo de Vida de PUT /api/clientes/{id}

```text
1. Cliente HTTP envia:
   PUT /api/clientes/12345678-1234-1234-1234-123456789012
   Content-Type: application/json
   
   {
     "email": "novo_email@example.com",
     "role": "Gerente"
   }

2. ASP.NET Core:
   → Deserializa JSON → AtualizarClienteRequest
   → Model Binding valida (ambos opcionais)
   → Se inválido (ex: email com formato errado) → 400 Bad Request

3. Controller:
   → Valida ID não vazio
   → Chama Service.UpdateAsync(id, request)

4. Service:
   → Busca Cliente pelo ID
   → Se não encontrar → NotFoundException → 404
   → Se email foi informado:
      - Valida se já existe em outro cliente
      - Se existe → DuplicateEmailException → 409
   → Se role foi informado:
      - Valida se é enum válido
      - Se inválido → InvalidRoleException → 400
   → Atualiza apenas campos fornecidos
   → Chama Repository.UpdateAsync()

5. Repository:
   → Persiste mudanças
   → _context.SaveChangesAsync()
   → Atualiza DataUltimaAtualizacao automaticamente

6. Service:
   → Mapeia Cliente → ClienteResponse
   → Retorna response

7. Controller:
   → Retorna 200 OK com ClienteResponse

8. Cliente recebe:
   Response 200 OK
   Body: { id, email, cpf, role, dataCriacao, dataUltimaAtualizacao }
```

### Status HTTP para PUT

| Código | Situação | Exemplo |
|--------|----------|---------|
| **200 OK** | Cliente atualizado com sucesso | Dados válidos, operação completa |
| **400 Bad Request** | Dados inválidos | Email com formato errado, role inválido |
| **404 Not Found** | Cliente não existe | ID válido mas não no BD |
| **409 Conflict** | Email duplicado | Email já existe em outro cliente |
| **500 Internal Error** | Erro servidor | Exceção não tratada |

---

## 🔍 Detalhes

### AtualizarClienteRequest - Campos Opcionais

```csharp
public class AtualizarClienteRequest
{
    // ❌ OPCIONAL - se nulo/vazio, não atualiza
    public string Email { get; set; }

    // ❌ NÃO ESTÁ AQUI - CPF é imutável
    // public string Cpf { get; set; }

    // ❌ OPCIONAL - se nulo/vazio, não atualiza
    public string Role { get; set; }
}
```

### Lógica de Atualização Parcial

```csharp
public async Task<ClienteResponse> UpdateAsync(Guid id, AtualizarClienteRequest request)
{
    // 1️⃣ Buscar cliente existente
    var cliente = await _repository.GetByIdAsync(id);
    if (cliente == null)
        throw new NotFoundException("Cliente", id);

    // 2️⃣ Atualizar email (se informado)
    if (!string.IsNullOrEmpty(request.Email))
    {
        // Validar se email já existe em OUTRO cliente
        if (request.Email != cliente.Email.Valor && 
            await _repository.ExistsByEmailAsync(request.Email))
        {
            throw new DuplicateEmailException(request.Email);
        }

        // Criar novo Email (Value Object valida)
        cliente.AtualizarEmail(Email.Criar(request.Email));
    }

    // 3️⃣ Atualizar role (se informado)
    if (!string.IsNullOrEmpty(request.Role))
    {
        if (!Enum.TryParse<Role>(request.Role, ignoreCase: true, out var role))
            throw new InvalidRoleException(request.Role);

        cliente.AtualizarRole(role);
    }

    // 4️⃣ Persistir (DataUltimaAtualizacao é atualizado automaticamente)
    await _repository.UpdateAsync(cliente);

    // 5️⃣ Retornar response
    return MapToResponse(cliente);
}
```

### Comparação: Criação vs Atualização

| Aspecto | POST (Criar) | PUT (Atualizar) |
|--------|-------------|-----------------|
| **Email** | ✅ Obrigatório | ❌ Opcional |
| **CPF** | ✅ Obrigatório | ❌ NÃO permitido |
| **Role** | ❌ Opcional (padrão) | ❌ Opcional |
| **ID** | ⚙️ Gerado pelo BD | 📍 Vem pela rota |
| **Validação Duplicata** | Sempre | Apenas se informado |
| **Pode ser vazio** | ❌ Não | ✅ Sim (noop) |

---

## ✅ Resultado Esperado

### Exemplos de Requisição

#### ✅ Sucesso - Atualizar Email

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "novo_email@example.com"
  }'
```

Response 200 OK:

```json
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "novo_email@example.com",
  "cpf": "123.456.789-00",
  "role": "Cliente",
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T14:45:00Z"  // ← Atualizado
}
```

#### ✅ Sucesso - Atualizar Role

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{
    "role": "Gerente"
  }'
```

Response 200 OK:

```json
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "novo_email@example.com",  // ← Mantém anterior
  "cpf": "123.456.789-00",
  "role": "Gerente",  // ← Atualizado
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T14:50:00Z"  // ← Atualizado
}
```

#### ✅ Sucesso - Atualizar Ambos

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "outro@example.com",
    "role": "Admin"
  }'
```

Response 200 OK:

```json
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "outro@example.com",  // ← Atualizado
  "cpf": "123.456.789-00",
  "role": "Admin",  // ← Atualizado
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T15:00:00Z"  // ← Atualizado
}
```

#### ✅ Sucesso - Sem Mudanças (noop)

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{}'
```

Response 200 OK:

```json
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "outro@example.com",
  "cpf": "123.456.789-00",
  "role": "Admin",
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T15:00:00Z"  // ← Não muda se nenhum campo informado
}
```

#### ❌ Erro - ID Inválido

```bash
curl -X PUT "http://localhost:5000/api/clientes/00000000-0000-0000-0000-000000000000" \
  -H "Content-Type: application/json" \
  -d '{"role": "Gerente"}'
```

Response 400 Bad Request:

```json
{
  "mensagem": "ID não pode ser vazio",
  "statusCode": 400
}
```

#### ❌ Erro - Cliente Não Existe

```bash
curl -X PUT "http://localhost:5000/api/clientes/99999999-9999-9999-9999-999999999999" \
  -H "Content-Type: application/json" \
  -d '{"role": "Gerente"}'
```

Response 404 Not Found:

```json
{
  "mensagem": "Cliente com ID '99999999-9999-9999-9999-999999999999' não encontrado",
  "statusCode": 404
}
```

#### ❌ Erro - Email Duplicado

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "joao@example.com"  // ← Já pertence a outro cliente!
  }'
```

Response 409 Conflict:

```json
{
  "mensagem": "Email 'joao@example.com' já está registrado",
  "statusCode": 409
}
```

#### ❌ Erro - Role Inválido

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{
    "role": "SuperAdmin"  // ← Role inválido!
  }'
```

Response 400 Bad Request:

```json
{
  "mensagem": "Role 'SuperAdmin' é inválido. Use: Cliente, Gerente, Admin",
  "statusCode": 400
}
```

---

## 📝 Modificação do Controlador

### Adicionar Método PutAsync

```csharp
/// <summary>
/// Atualiza um cliente existente (atualização parcial permitida)
/// </summary>
/// <param name="id">ID do cliente a atualizar</param>
/// <param name="request">Dados a atualizar (todos opcionais)</param>
/// <returns>200 OK com dados atualizados</returns>
/// <remarks>
/// Atualização Parcial:
/// - Email: opcional, se informado, atualiza
/// - Role: opcional, se informado, atualiza
/// - CPF: NÃO pode ser atualizado (imutável)
/// 
/// Validações:
/// - ID não pode ser vazio
/// - Cliente deve existir
/// - Email deve ser válido se informado
/// - Email não pode estar duplicado
/// - Role deve ser válido se informado
/// 
/// Respostas:
/// - 200 OK: Atualizado com sucesso
/// - 400 Bad Request: ID inválido ou dados inválidos
/// - 404 Not Found: Cliente não existe
/// - 409 Conflict: Email já existe em outro cliente
/// </remarks>
/// <response code="200">Cliente atualizado com sucesso</response>
/// <response code="400">Dados inválidos</response>
/// <response code="404">Cliente não encontrado</response>
/// <response code="409">Email duplicado</response>
/// <example>
/// PUT /api/clientes/12345678-1234-1234-1234-123456789012
/// Content-Type: application/json
/// 
/// {
///   "email": "novo@example.com",
///   "role": "Gerente"
/// }
/// 
/// Response 200 OK:
/// {
///   "id": "12345678-1234-1234-1234-123456789012",
///   "email": "novo@example.com",
///   "cpf": "123.456.789-00",
///   "role": "Gerente",
///   "dataCriacao": "2025-01-15T10:30:00Z",
///   "dataUltimaAtualizacao": "2025-01-21T15:30:00Z"
/// }
/// </example>
[HttpPut("{id}")]
[ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status409Conflict)]
public async Task<ActionResult<ClienteResponse>> PutAsync(
    Guid id,
    AtualizarClienteRequest request)
{
    // ✅ Validar ID
    if (id == Guid.Empty)
        return BadRequest(new { mensagem = "ID não pode ser vazio" });

    // ✅ Validar request não nulo
    if (request == null)
        return BadRequest(new { mensagem = "Request não pode ser nulo" });

    try
    {
        // ✅ Chamar serviço (valida cliente existe, duplicata, etc)
        var cliente = await _service.UpdateAsync(id, request);

        // ✅ Retornar 200 OK
        return Ok(cliente);
    }
    catch (NotFoundException)
    {
        // Middleware capturará
        throw;
    }
    catch (DuplicateEmailException)
    {
        // Middleware capturará
        throw;
    }
    catch (InvalidRoleException)
    {
        // Middleware capturará
        throw;
    }
}
```

---

## 📦 Expandir IClienteService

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
    Task<ClienteResponse> CreateAsync(RegistrarClienteRequest request);

    // NOVO - Atualizar
    Task<ClienteResponse> UpdateAsync(Guid id, AtualizarClienteRequest request);

    // ... Delete virá no PASSO 25 ...
}
```

---

## 🧪 Teste Prático

### Via cURL

```bash
# 1. Atualizar email (sucesso)
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{"email":"novo@example.com"}' \
  -v

# 2. Atualizar role (sucesso)
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{"role":"Gerente"}'

# 3. Atualizar ambos (sucesso)
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{"email":"outro@example.com","role":"Admin"}'

# 4. Enviar vazio (noop, sem erro)
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{}'

# 5. Email duplicado (erro 409)
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{"email":"joao@example.com"}'

# 6. Role inválido (erro 400)
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -H "Content-Type: application/json" \
  -d '{"role":"SuperAdmin"}'

# 7. Cliente não existe (erro 404)
curl -X PUT "http://localhost:5000/api/clientes/99999999-9999-9999-9999-999999999999" \
  -H "Content-Type: application/json" \
  -d '{"email":"teste@example.com"}'
```

### Via Scalar/Swagger

1. Acessar <http://localhost:5000/scalar>
2. Procurar `PUT /api/clientes/{id}`
3. Clicar "Try it out"
4. Informar ID e dados:
   ```json
   {
     "email": "novo@example.com",
     "role": "Gerente"
   }
   ```
5. Observe resposta 200 OK

---

## 💡 Por que?

1. **Atualização Parcial**: Campos opcionais permitem atualizações flexíveis
2. **Imutabilidade Inteligente**: CPF não pode mudar (regra de negócio)
3. **Validação em Camadas**: DTO, Service, BD
4. **Tratamento de Erro**: Exceções claras para cada situação
5. **Auditoria**: DataUltimaAtualizacao rastreado automaticamente

---

## 📋 Checklist de Implementação

- ✅ Método `PutAsync(Guid id, AtualizarClienteRequest)` adicionado
- ✅ HTTP Verb: `[HttpPut("{id}")]`
- ✅ Validação ID não vazio
- ✅ Validação request não nulo
- ✅ Retorna 200 OK
- ✅ ProducesResponseType documentado (200, 400, 404, 409)
- ✅ XML documentation completa com exemplo
- ✅ Atualização parcial implementada no service
- ✅ Exceções lançadas são capturadas pelo middleware

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (paginação)
✅ PASSO 21: GET /api/clientes/filtrados (filtros)
✅ PASSO 22: Validações Global
✅ PASSO 23: POST /api/clientes
✅ PASSO 24: PUT /api/clientes/{id}               (ESTE PASSO)
⏳ PASSO 25: DELETE /api/clientes/{id}
⏳ PASSO 26: Endpoints Endereco
⏳ PASSO 27: Tratamento Avançado
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 25: DELETE /api/clientes/{id}

Implementar soft delete de cliente (marca como Ativo = false).

### ➡️ PASSO 26: Endpoints para Endereco

GET/POST/PUT/DELETE para endereços de clientes (relação 1:N).

### ➡️ PASSO 27: Tratamento Avançado

Buscas complexas, inclusões de relacionamentos, etc.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 24 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 5 (Endpoints POST/PUT/DELETE): 2/5 arquivos ✅ (POST Create + PUT Update)
