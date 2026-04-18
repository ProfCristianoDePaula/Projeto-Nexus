# 🚀 GUIA RÁPIDO - PASSOS 21-27: ENDPOINTS CLIENTES

## 📋 Tabela de Endpoints

| Passo | Método | Endpoint | DTO Request | DTO Response | Descrição |
|-------|--------|----------|-------------|--------------|-----------|
| **21** | `GET` | `/api/clientes/{id}` | ─ | ClienteResponseDto | Obter cliente por ID |
| **22** | `GET` | `/api/clientes/email/{email}` | ─ | ClienteResponseDto | Obter cliente por email |
| **23** | `GET` | `/api/clientes?page=1&pageSize=20` | ─ | PaginatedResponse<ClienteListaDto> | Listar com paginação |
| **24** | `PUT` | `/api/clientes/{id}` | EditarClienteRequestDto | ClienteResponseDto | Editar cliente |
| **25** | `DELETE` | `/api/clientes/{id}` | ─ | DeletarClienteResponseDto | Soft delete |
| **26** | `GET` | `/api/clientes/buscar?termo=...&page=1&pageSize=20` | ─ | PaginatedResponse<ClienteListaDto> | Buscar clientes |
| **27** | CRUD | `/api/clientes/{clienteId}/enderecos` | CriarEnderecoRequestDto | EnderecoResponseDto | CRUD de endereços |

---

## 🔧 PASSO 21: GET /api/clientes/{id}

### Implementação no Controller

```csharp
[HttpGet("{id}")]
[Authorize]
public async Task<IActionResult> ObterPorId([FromRoute] Guid id)
{
    var cliente = await _clienteService.ObterPorIdAsync(id);
    
    if (cliente == null)
        return NotFound(new { erro = $"Cliente com ID {id} não encontrado" });
    
    return Ok(cliente);
}
```

### Teste com cURL
```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

### Resposta
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "João Silva",
  "email": "joao@example.com",
  "cpfFormatado": "123.456.789-00",
  "role": "Cliente"
}
```

---

## 🔧 PASSO 22: GET /api/clientes/email/{email}

### Implementação no Controller

```csharp
[HttpGet("email/{email}")]
[AllowAnonymous]  // Email é público (recuperação de senha, etc)
public async Task<IActionResult> ObterPorEmail([FromRoute] string email)
{
    if (string.IsNullOrWhiteSpace(email))
        return BadRequest(new { erro = "Email não pode ser vazio" });
    
    var cliente = await _clienteService.ObterPorEmailAsync(email.ToLower());
    
    if (cliente == null)
        return NotFound(new { erro = $"Cliente com email {email} não encontrado" });
    
    return Ok(cliente);
}
```

### Teste
```bash
curl -X GET "http://localhost:5000/api/clientes/email/joao@example.com"
```

---

## 🔧 PASSO 23: GET /api/clientes (Paginação)

### Criar DTO de Query

```csharp
public record ListarClientesQueryDto(
    [FromQuery(Name = "page")] int PageNumber = 1,
    [FromQuery(Name = "pageSize")] int PageSize = 20
);
```

### Implementação no Controller

```csharp
[HttpGet]
[Authorize]
public async Task<IActionResult> Listar(
    [FromQuery(Name = "page")] int pageNumber = 1,
    [FromQuery(Name = "pageSize")] int pageSize = 20)
{
    try
    {
        var resultado = await _clienteService.ListarComPaginacaoAsync(pageNumber, pageSize);
        return Ok(resultado);
    }
    catch (ArgumentException ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

### Teste
```bash
# Primeira página, 20 registros
curl -X GET "http://localhost:5000/api/clientes?page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"

# Segunda página, 50 registros
curl -X GET "http://localhost:5000/api/clientes?page=2&pageSize=50" \
  -H "Authorization: Bearer {token}"
```

### Resposta
```json
{
  "items": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "nomeCompleto": "João Silva",
      "email": "joao@example.com",
      "cpfFormatado": "123.456.789-00",
      "role": "Cliente",
      "ativo": true,
      "dataCriacao": "2024-04-13T10:30:00Z",
      "dataAtualizacao": "2024-04-13T10:30:00Z"
    }
  ],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 8,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

---

## 🔧 PASSO 24: PUT /api/clientes/{id} (Editar)

### Criar DTO de Request

```csharp
public record EditarClienteRequestDto(
    string NomeCompleto,
    string Email
);
```

### Implementação no Controller

```csharp
[HttpPut("{id}")]
[Authorize]
public async Task<IActionResult> Editar(
    [FromRoute] Guid id,
    [FromBody] EditarClienteRequestDto request)
{
    if (!ModelState.IsValid)
        return BadRequest(ModelState);
    
    try
    {
        var resultado = await _clienteService.EditarAsync(id, request.NomeCompleto, request.Email);
        return Ok(resultado);
    }
    catch (ArgumentException ex)
    {
        return NotFound(new { erro = ex.Message });
    }
    catch (Exception ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

### Teste
```bash
curl -X PUT "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "João Silva Novo",
    "email": "joao.novo@example.com"
  }'
```

---

## 🔧 PASSO 25: DELETE /api/clientes/{id} (Soft Delete)

### Implementação no Controller

```csharp
[HttpDelete("{id}")]
[Authorize]
public async Task<IActionResult> Deletar([FromRoute] Guid id)
{
    try
    {
        await _clienteService.DeletarClienteAsync(id);
        
        return Ok(new DeletarClienteResponseDto(
            Sucesso: true,
            Mensagem: "Cliente deletado com sucesso",
            DataDeleção: DateTime.UtcNow,
            ClienteId: id
        ));
    }
    catch (ArgumentException ex)
    {
        return NotFound(new { erro = ex.Message });
    }
    catch (Exception ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

### Teste
```bash
curl -X DELETE "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

### Resposta
```json
{
  "sucesso": true,
  "mensagem": "Cliente deletado com sucesso",
  "dataDeleção": "2024-04-13T15:45:00Z",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000"
}
```

---

## 🔧 PASSO 26: GET /api/clientes/buscar (Busca com Paginação)

### Implementação no Controller

```csharp
[HttpGet("buscar")]
[Authorize]
public async Task<IActionResult> Buscar(
    [FromQuery(Name = "termo")] string termo,
    [FromQuery(Name = "page")] int pageNumber = 1,
    [FromQuery(Name = "pageSize")] int pageSize = 20)
{
    try
    {
        var resultado = await _clienteService.BuscarAsync(termo, pageNumber, pageSize);
        
        return Ok(new ResultadoBuscaDto<ClienteListaDto>(
            Termo: termo,
            TotalEncontrados: resultado.TotalCount,
            Resultado: resultado
        ));
    }
    catch (ArgumentException ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

### Teste
```bash
# Buscar por nome
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=João&page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"

# Buscar por email
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=test@example.com&page=1&pageSize=10" \
  -H "Authorization: Bearer {token}"

# Buscar por CPF
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=12345678900&page=1&pageSize=10" \
  -H "Authorization: Bearer {token}"

# Buscar por endereço (cidade)
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=São%20Paulo&page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

---

## 🔧 PASSO 27: CRUD de Endereços

### 27.1 POST: Criar Endereço

```csharp
[HttpPost("{clienteId}/enderecos")]
[Authorize]
public async Task<IActionResult> CriarEndereco(
    [FromRoute] Guid clienteId,
    [FromBody] CriarEnderecoRequestDto request)
{
    if (!ModelState.IsValid)
        return BadRequest(ModelState);
    
    try
    {
        // Validar que cliente existe
        var cliente = await _context.Clientes.FindAsync(clienteId);
        if (cliente == null)
            return NotFound(new { erro = "Cliente não encontrado" });
        
        // Criar endereço
        var endereco = new Endereco(
            clienteId,
            tipo: (TipoEndereco)request.Tipo,
            cep: request.Cep,
            logradouro: request.Logradouro,
            bairro: request.Bairro,
            cidade: request.Cidade,
            estado: request.Estado,
            numero: request.Numero,
            complemento: request.Complemento,
            ehPrincipal: request.EhPrincipal
        );
        
        cliente.AdicionarEndereco(endereco);
        await _context.SaveChangesAsync();
        
        return CreatedAtAction(nameof(ObterEndereco), 
            new { clienteId, enderecoId = endereco.Id }, 
            endereco.Adapt<EnderecoResponseDto>());
    }
    catch (DomainException ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

### 27.2 GET: Obter Endereço

```csharp
[HttpGet("{clienteId}/enderecos/{enderecoId}")]
[Authorize]
public async Task<IActionResult> ObterEndereco(
    [FromRoute] Guid clienteId,
    [FromRoute] Guid enderecoId)
{
    var endereco = await _context.Enderecos
        .FirstOrDefaultAsync(e => e.Id == enderecoId && e.ClienteId == clienteId);
    
    if (endereco == null)
        return NotFound();
    
    return Ok(endereco.Adapt<EnderecoResponseDto>());
}
```

### 27.3 GET: Listar Endereços do Cliente

```csharp
[HttpGet("{clienteId}/enderecos")]
[Authorize]
public async Task<IActionResult> ListarEnderecos([FromRoute] Guid clienteId)
{
    var enderecos = await _context.Enderecos
        .Where(e => e.ClienteId == clienteId)
        .ToListAsync();
    
    return Ok(enderecos.Adapt<List<EnderecoListaDto>>());
}
```

### 27.4 PUT: Editar Endereço

```csharp
[HttpPut("{clienteId}/enderecos/{enderecoId}")]
[Authorize]
public async Task<IActionResult> EditarEndereco(
    [FromRoute] Guid clienteId,
    [FromRoute] Guid enderecoId,
    [FromBody] EditarEnderecoRequestDto request)
{
    var endereco = await _context.Enderecos
        .FirstOrDefaultAsync(e => e.Id == enderecoId && e.ClienteId == clienteId);
    
    if (endereco == null)
        return NotFound();
    
    try
    {
        endereco.Editar(
            tipo: (TipoEndereco)request.Tipo,
            cep: request.Cep,
            logradouro: request.Logradouro,
            bairro: request.Bairro,
            cidade: request.Cidade,
            estado: request.Estado,
            numero: request.Numero,
            complemento: request.Complemento,
            ehPrincipal: request.EhPrincipal
        );
        
        await _context.SaveChangesAsync();
        return Ok(endereco.Adapt<EnderecoResponseDto>());
    }
    catch (DomainException ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

### 27.5 DELETE: Deletar Endereço

```csharp
[HttpDelete("{clienteId}/enderecos/{enderecoId}")]
[Authorize]
public async Task<IActionResult> DeletarEndereco(
    [FromRoute] Guid clienteId,
    [FromRoute] Guid enderecoId)
{
    var endereco = await _context.Enderecos
        .FirstOrDefaultAsync(e => e.Id == enderecoId && e.ClienteId == clienteId);
    
    if (endereco == null)
        return NotFound();
    
    try
    {
        endereco.DeletarLogicamente();
        await _context.SaveChangesAsync();
        
        return Ok(new DeletarEnderecoResponseDto(
            Sucesso: true,
            Mensagem: "Endereço deletado com sucesso",
            DataDeleção: DateTime.UtcNow
        ));
    }
    catch (DomainException ex)
    {
        return BadRequest(new { erro = ex.Message });
    }
}
```

---

## 📝 DTOs Faltantes a Criar

Você precisa criar em `EnderecoDtos.cs` ou novo arquivo:

```csharp
public record EditarClienteRequestDto(
    string NomeCompleto,
    string Email
);

public record DeletarClienteResponseDto(
    bool Sucesso,
    string Mensagem,
    DateTime DataDeleção,
    Guid ClienteId
);
```

---

## 🎯 Checklist de Implementação

### Arquivo: `ClientesController.cs`
- [ ] PASSO 21: GET /{id}
- [ ] PASSO 22: GET /email/{email}
- [ ] PASSO 23: GET (com paginação)
- [ ] PASSO 24: PUT /{id}
- [ ] PASSO 25: DELETE /{id}
- [ ] PASSO 26: GET /buscar

### Arquivo: `EnderecoesController.cs` (novo) ou rotas aninhadas
- [ ] PASSO 27.1: POST /{clienteId}/enderecos
- [ ] PASSO 27.2: GET /{clienteId}/enderecos/{enderecoId}
- [ ] PASSO 27.3: GET /{clienteId}/enderecos
- [ ] PASSO 27.4: PUT /{clienteId}/enderecos/{enderecoId}
- [ ] PASSO 27.5: DELETE /{clienteId}/enderecos/{enderecoId}

---

## 🧪 Testar Tudo

```bash
# Compilar
dotnet build

# Rodar projeto
dotnet run

# Testar endpoints (no Postman ou cURL)
# Use os exemplos acima para cada PASSO
```

---

**✅ Pronto! Agora é com você!** 🚀
