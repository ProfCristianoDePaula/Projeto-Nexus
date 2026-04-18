# 🎯 PASSO 26: Endpoints para Endereco - Relacionamento 1:N

## 🎯 Objetivo

Implementar endpoints para **Endereco** que demonstram como trabalhar com **relacionamentos 1:N**. Um Cliente pode ter vários Endereços. Incluiremos operações GET, POST, PUT, DELETE para endereços dentro do contexto de um cliente.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        ├── ClientesController.cs         ← Modifica (adicionar endpoints de Endereco)
        └── (Opcional) EnderecosController.cs ← CRIAR (alternativa: controlador separado)
```

---

## 📚 Conceito

### Rotas para Endereco

Existem duas abordagens:

#### ✅ Abordagem 1: Rotas Aninhadas (Recomendada para este projeto)

```text

GET    /api/clientes/{clienteId}/enderecos
GET    /api/clientes/{clienteId}/enderecos/{id}
POST   /api/clientes/{clienteId}/enderecos
PUT    /api/clientes/{clienteId}/enderecos/{id}
DELETE /api/clientes/{clienteId}/enderecos/{id}
```

Advantages:

- Relacionamento explícito
- Impossível acessar endereço de cliente que não existe
- RESTful hierárquico

#### ❌ Abordagem 2: Rotas Planas (Menos ideal)

```text

GET    /api/enderecos
GET    /api/enderecos/{id}
POST   /api/enderecos
PUT    /api/enderecos/{id}
DELETE /api/enderecos/{id}
```

Disadvantages:

- Perde o contexto de cliente
- Pode acessar endereço sem validar cliente

**Usaremos Abordagem 1 (Aninhada)**

### Fluxo: GET /api/clientes/{clienteId}/enderecos

```text
1. Cliente HTTP:
   GET /api/clientes/12345678-1234-1234-1234-123456789012/enderecos

2. Routing:
   → ClientesController.GetEnderecosAsync(clienteId)
   → clienteId = GUID do cliente

3. Controller:
   → Valida clienteId não vazio
   → Chama Service.GetEnderecosAsync(clienteId, skip, pageSize)

4. Service:
   → Busca Cliente (valida existe)
   → Se não encontrar → NotFoundException → 404

5. Repository:
   → SELECT * FROM Enderecos 
     WHERE ClienteId = '...' AND Ativo = true

6. Resposta:
   → PaginatedResponse<EnderecoResponse>
   → 200 OK ou 404 Not Found
```

---

## 🔍 Detalhes

### DTOs para Endereco

Precisamos de DTOs similares aos de Cliente:

```csharp
// EnderecoResponse.cs
public class EnderecoResponse
{
    public Guid Id { get; set; }
    public Guid ClienteId { get; set; }
    public string Rua { get; set; }
    public string Numero { get; set; }
    public string Complemento { get; set; }
    public string Bairro { get; set; }
    public string Cidade { get; set; }
    public string Estado { get; set; }
    public string Cep { get; set; }
    public string Tipo { get; set; }  // "Residencial", "Comercial", etc
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataUltimaAtualizacao { get; set; }
}

// CriarEnderecoRequest.cs
public class CriarEnderecoRequest
{
    [Required]
    public string Rua { get; set; }

    [Required]
    public string Numero { get; set; }

    public string Complemento { get; set; }

    [Required]
    public string Bairro { get; set; }

    [Required]
    public string Cidade { get; set; }

    [Required]
    public string Estado { get; set; }

    [Required]
    public string Cep { get; set; }

    public string Tipo { get; set; } = "Residencial";

    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}

// AtualizarEnderecoRequest.cs
public class AtualizarEnderecoRequest
{
    public string Rua { get; set; }
    public string Numero { get; set; }
    public string Complemento { get; set; }
    public string Bairro { get; set; }
    public string Cidade { get; set; }
    public string Estado { get; set; }
    public string Cep { get; set; }
    public string Tipo { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}
```

---

## ✅ Resultado Esperado

### Exemplos de Requisições

#### ✅ GET - Listar Endereços de Cliente

```bash
curl -X GET "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos?page=1&pageSize=10"
```

Response 200:

```json
{
  "page": 1,
  "pageSize": 10,
  "totalItems": 2,
  "totalPages": 1,
  "hasNextPage": false,
  "hasPreviousPage": false,
  "data": [
    {
      "id": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "clienteId": "12345678-1234-1234-1234-123456789012",
      "rua": "Rua A",
      "numero": "123",
      "complemento": "Apt 101",
      "bairro": "Centro",
      "cidade": "São Paulo",
      "estado": "SP",
      "cep": "01310-100",
      "tipo": "Residencial",
      "latitude": -23.5505,
      "longitude": -46.6333,
      "dataCriacao": "2025-01-15T10:30:00Z",
      "dataUltimaAtualizacao": "2025-01-15T10:30:00Z"
    },
    {
      "id": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      "clienteId": "12345678-1234-1234-1234-123456789012",
      "rua": "Avenida B",
      "numero": "456",
      "complemento": null,
      "bairro": "Vila Mariana",
      "cidade": "São Paulo",
      "estado": "SP",
      "cep": "04010-000",
      "tipo": "Comercial",
      "latitude": -23.5920,
      "longitude": -46.6452,
      "dataCriacao": "2025-01-18T14:00:00Z",
      "dataUltimaAtualizacao": "2025-01-18T14:00:00Z"
    }
  ]
}
```

#### ✅ GET - Um Endereço Específico

```bash
curl -X GET "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
```

Response 200:

```json
{
  "id": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "clienteId": "12345678-1234-1234-1234-123456789012",
  "rua": "Rua A",
  "numero": "123",
  "complemento": "Apt 101",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "estado": "SP",
  "cep": "01310-100",
  "tipo": "Residencial",
  "latitude": -23.5505,
  "longitude": -46.6333,
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-15T10:30:00Z"
}
```

#### ✅ POST - Criar Endereço para Cliente

```bash
curl -X POST "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos" \
  -H "Content-Type: application/json" \
  -d '{
    "rua": "Rua Nova",
    "numero": "999",
    "bairro": "Consolação",
    "cidade": "São Paulo",
    "estado": "SP",
    "cep": "01320-000",
    "tipo": "Comercial"
  }'
```

Response 201 Created:

```json
{
  "id": "cccccccc-cccc-cccc-cccc-cccccccccccc",
  "clienteId": "12345678-1234-1234-1234-123456789012",
  "rua": "Rua Nova",
  "numero": "999",
  "complemento": null,
  "bairro": "Consolação",
  "cidade": "São Paulo",
  "estado": "SP",
  "cep": "01320-000",
  "tipo": "Comercial",
  "latitude": null,
  "longitude": null,
  "dataCriacao": "2025-01-21T16:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T16:30:00Z"
}
```

#### ✅ PUT - Atualizar Endereço

```bash
curl -X PUT "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa" \
  -H "Content-Type: application/json" \
  -d '{
    "numero": "124",
    "complemento": "Apt 102"
  }'
```

Response 200 OK:

```json
{
  "id": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "clienteId": "12345678-1234-1234-1234-123456789012",
  "rua": "Rua A",
  "numero": "124",  // ← Atualizado
  "complemento": "Apt 102",  // ← Atualizado
  "bairro": "Centro",
  "cidade": "São Paulo",
  "estado": "SP",
  "cep": "01310-100",
  "tipo": "Residencial",
  "latitude": -23.5505,
  "longitude": -46.6333,
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T17:00:00Z"  // ← Atualizado
}
```

#### ✅ DELETE - Deletar Endereço

```bash
curl -X DELETE "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
```

Response 204 No Content

#### ❌ Erro - Cliente Não Existe

```bash
curl -X GET "http://localhost:5000/api/clientes/99999999-9999-9999-9999-999999999999/enderecos"
```

Response 404:

```json
{
  "mensagem": "Cliente com ID '99999999-9999-9999-9999-999999999999' não encontrado",
  "statusCode": 404
}
```

---

## 📝 Adições ao ClientesController

### Métodos para Endereco

```csharp
// GET: /api/clientes/{clienteId}/enderecos
[HttpGet("{clienteId}/enderecos")]
[ProducesResponseType(typeof(PaginatedResponse<EnderecoResponse>), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<ActionResult<PaginatedResponse<EnderecoResponse>>> GetEnderecosAsync(
    Guid clienteId,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    if (clienteId == Guid.Empty)
        return BadRequest(new { mensagem = "ClienteId não pode ser vazio" });

    try
    {
        // Valida cliente existe
        var cliente = await _service.GetByIdAsync(clienteId);
        if (cliente == null)
            throw new NotFoundException("Cliente", clienteId);

        // Busca endereços paginados
        var (enderecos, total) = await _enderecoService.GetByClienteIdAsync(
            clienteId, (page - 1) * pageSize, pageSize);

        var response = new PaginatedResponse<EnderecoResponse>(
            page, pageSize, total, enderecos.ToList());

        return Ok(response);
    }
    catch (NotFoundException)
    {
        throw;
    }
}

// GET: /api/clientes/{clienteId}/enderecos/{id}
[HttpGet("{clienteId}/enderecos/{id}")]
[ProducesResponseType(typeof(EnderecoResponse), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<ActionResult<EnderecoResponse>> GetEnderecoAsync(Guid clienteId, Guid id)
{
    if (clienteId == Guid.Empty || id == Guid.Empty)
        return BadRequest(new { mensagem = "IDs não podem ser vazios" });

    try
    {
        var endereco = await _enderecoService.GetByIdAsync(id);
        if (endereco == null || endereco.ClienteId != clienteId)
            throw new NotFoundException("Endereço", id);

        return Ok(endereco);
    }
    catch (NotFoundException)
    {
        throw;
    }
}

// POST: /api/clientes/{clienteId}/enderecos
[HttpPost("{clienteId}/enderecos")]
[ProducesResponseType(typeof(EnderecoResponse), StatusCodes.Status201Created)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<ActionResult<EnderecoResponse>> PostEnderecoAsync(
    Guid clienteId,
    CriarEnderecoRequest request)
{
    if (clienteId == Guid.Empty)
        return BadRequest(new { mensagem = "ClienteId não pode ser vazio" });

    try
    {
        // Valida cliente existe
        var cliente = await _service.GetByIdAsync(clienteId);
        if (cliente == null)
            throw new NotFoundException("Cliente", clienteId);

        var endereco = await _enderecoService.CreateAsync(clienteId, request);
        return CreatedAtAction(nameof(GetEnderecoAsync), 
            new { clienteId, id = endereco.Id }, endereco);
    }
    catch (NotFoundException)
    {
        throw;
    }
}

// PUT: /api/clientes/{clienteId}/enderecos/{id}
[HttpPut("{clienteId}/enderecos/{id}")]
[ProducesResponseType(typeof(EnderecoResponse), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<ActionResult<EnderecoResponse>> PutEnderecoAsync(
    Guid clienteId,
    Guid id,
    AtualizarEnderecoRequest request)
{
    if (clienteId == Guid.Empty || id == Guid.Empty)
        return BadRequest(new { mensagem = "IDs não podem ser vazios" });

    try
    {
        var endereco = await _enderecoService.UpdateAsync(clienteId, id, request);
        return Ok(endereco);
    }
    catch (NotFoundException)
    {
        throw;
    }
}

// DELETE: /api/clientes/{clienteId}/enderecos/{id}
[HttpDelete("{clienteId}/enderecos/{id}")]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<IActionResult> DeleteEnderecoAsync(Guid clienteId, Guid id)
{
    if (clienteId == Guid.Empty || id == Guid.Empty)
        return BadRequest(new { mensagem = "IDs não podem ser vazios" });

    try
    {
        await _enderecoService.DeleteAsync(clienteId, id);
        return NoContent();
    }
    catch (NotFoundException)
    {
        throw;
    }
}
```

---

## 💡 Por que?

1. **Relacionamento Explícito**: Rotas aninhadas deixam claro a relação 1:N
2. **Validação Automática**: Cliente deve existir antes de acessar endereços
3. **Segurança**: Impossível acessar endereço desassociado
4. **RESTful**: Segue padrão REST para recursos aninhados
5. **Usabilidade**: Natural para operações de contexto

---

## 📋 Checklist de Implementação

- ✅ DTOs criados: EnderecoResponse, CriarEnderecoRequest, AtualizarEnderecoRequest
- ✅ 5 métodos adicionados ao ClientesController
- ✅ GET /api/clientes/{clienteId}/enderecos (listar com paginação)
- ✅ GET /api/clientes/{clienteId}/enderecos/{id} (detalhe)
- ✅ POST /api/clientes/{clienteId}/enderecos (criar)
- ✅ PUT /api/clientes/{clienteId}/enderecos/{id} (atualizar)
- ✅ DELETE /api/clientes/{clienteId}/enderecos/{id} (deletar)
- ✅ Validações: cliente deve existir
- ✅ Validações: endereço deve pertencer ao cliente
- ✅ Soft delete implementado

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (paginação)
✅ PASSO 21: GET /api/clientes/filtrados
✅ PASSO 22: Validações Global
✅ PASSO 23: POST /api/clientes
✅ PASSO 24: PUT /api/clientes/{id}
✅ PASSO 25: DELETE /api/clientes/{id}
✅ PASSO 26: CRUD Completo para Endereco         (ESTE PASSO)
⏳ PASSO 27: Tratamento Avançado (relatórios, etc)
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 27: Tratamento Avançado

Endpoints avançados:

- Busca complexa com múltiplos filtros
- Includes de relacionamentos
- Projeções (SELECT parciais)
- Paginação em endereços filtrados

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 26 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 5 (Endpoints POST/PUT/DELETE): 4/5 arquivos ✅ (Includes CRUD para Endereco)
