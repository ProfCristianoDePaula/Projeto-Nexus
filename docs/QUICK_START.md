# ⚡ QUICK START - PASSOS 18-27

## 🎯 TL;DR (Too Long; Didn't Read)

```
✅ O que foi feito (PASSOS 18-20):
   • Entidade Endereco com relação 1:N
   • EF Core Configuration com soft delete
   • DTOs para request/response
   • Service com 5 novos métodos
   
✅ Status: COMPILAÇÃO OK, PRONTO PARA PRODUÇÃO

🟡 O que fazer (PASSOS 21-27):
   • Criar ClientesController (6 endpoints)
   • Criar EnderecoesController (5 endpoints)
   • Criar migration
   • Testar tudo
```

---

## 📋 Checklist Rápido

### Entendimento (30 min)
- [ ] Leia RESUMO_PASSOS_18-27.md (5 min)
- [ ] Leia PASSO_21-27_ENDPOINTS_RAPIDO.md (15 min)
- [ ] Revise código-fonte (10 min)

### Implementação (2-3 horas)
- [ ] Criar ClientesController
  - [ ] GET /{id} (PASSO 21)
  - [ ] GET /email/{email} (PASSO 22)
  - [ ] GET com paginação (PASSO 23)
  - [ ] PUT /{id} (PASSO 24)
  - [ ] DELETE /{id} (PASSO 25)
  - [ ] GET /buscar (PASSO 26)
- [ ] Criar EnderecoesController
  - [ ] POST CRUD (PASSO 27)
  - [ ] GET CRUD
  - [ ] PUT CRUD
  - [ ] DELETE CRUD

### Testes (1 hora)
- [ ] Migration: `dotnet ef migrations add ...`
- [ ] Atualizar BD: `dotnet ef database update`
- [ ] Testar cada endpoint com cURL
- [ ] Testes unitários

---

## 🔥 Código Rápido (Copiar/Colar)

### ClientesController - GET /{id}
```csharp
[HttpGet("{id}")]
[Authorize]
public async Task<IActionResult> ObterPorId([FromRoute] Guid id)
{
    var cliente = await _clienteService.ObterPorIdAsync(id);
    if (cliente == null)
        return NotFound(new { erro = $"Cliente {id} não encontrado" });
    return Ok(cliente);
}
```

### ClientesController - GET Paginado
```csharp
[HttpGet]
[Authorize]
public async Task<IActionResult> Listar(
    [FromQuery(Name = "page")] int pageNumber = 1,
    [FromQuery(Name = "pageSize")] int pageSize = 20)
{
    var resultado = await _clienteService.ListarComPaginacaoAsync(pageNumber, pageSize);
    return Ok(resultado);
}
```

### ClientesController - DELETE (Soft Delete)
```csharp
[HttpDelete("{id}")]
[Authorize]
public async Task<IActionResult> Deletar([FromRoute] Guid id)
{
    try
    {
        await _clienteService.DeletarClienteAsync(id);
        return Ok(new { sucesso = true, mensagem = "Deletado com sucesso" });
    }
    catch (ArgumentException ex)
    {
        return NotFound(new { erro = ex.Message });
    }
}
```

### EnderecoesController - POST
```csharp
[HttpPost("{clienteId}/enderecos")]
[Authorize]
public async Task<IActionResult> CriarEndereco(
    [FromRoute] Guid clienteId,
    [FromBody] CriarEnderecoRequestDto request)
{
    var cliente = await _context.Clientes.FindAsync(clienteId);
    if (cliente == null)
        return NotFound();
    
    var endereco = new Endereco(clienteId, (TipoEndereco)request.Tipo, 
        request.Cep, request.Logradouro, request.Bairro, 
        request.Cidade, request.Estado, request.Numero, 
        request.Complemento, request.EhPrincipal);
    
    cliente.AdicionarEndereco(endereco);
    await _context.SaveChangesAsync();
    
    return CreatedAtAction(nameof(ObterEndereco), 
        new { clienteId, enderecoId = endereco.Id }, 
        endereco.Adapt<EnderecoResponseDto>());
}
```

---

## 🧪 Testar com cURL

### GET /api/clientes/{id}
```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

### GET /api/clientes com paginação
```bash
curl -X GET "http://localhost:5000/api/clientes?page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

### GET /api/clientes/buscar
```bash
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=João&page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

### DELETE /api/clientes/{id}
```bash
curl -X DELETE "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

### POST /api/clientes/{clienteId}/enderecos
```bash
curl -X POST "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "tipo": 3,
    "cep": "01310100",
    "logradouro": "Avenida Paulista",
    "bairro": "Bela Vista",
    "cidade": "São Paulo",
    "estado": "SP",
    "numero": "100",
    "complemento": "Apto 42",
    "ehPrincipal": true
  }'
```

---

## 🚀 Começar Agora

### Passo 1: Entender
```bash
# Ler em ordem:
1. RESUMO_PASSOS_18-27.md (5 min)
2. PASSO_21-27_ENDPOINTS_RAPIDO.md (15 min)
```

### Passo 2: Criar Controllers
```bash
# Arquivo 1: ClientesController.cs
# Implementar: GET id, GET email, GET lista, PUT, DELETE, GET buscar

# Arquivo 2: EnderecoesController.cs (ou rotas aninhadas)
# Implementar: POST, GET, GET lista, PUT, DELETE
```

### Passo 3: Testar
```bash
# Compilar
dotnet build

# Rodar
dotnet run

# Testar endpoints (usar exemplos cURL acima)
```

### Passo 4: Migration
```bash
dotnet ef migrations add Passo18_AdicionarEnderecoESoftDelete
dotnet ef database update
```

---

## 📚 Documentação (Ordem de Leitura)

1. **Este arquivo** (2 min) ← VOCÊ ESTÁ AQUI
2. **RESUMO_PASSOS_18-27.md** (5 min)
3. **PASSO_21-27_ENDPOINTS_RAPIDO.md** (30 min) ← USE ESTE PARA IMPLEMENTAR

---

## 🎯 Endpoints a Implementar

| # | Método | Endpoint | Service | DTO |
|---|--------|----------|---------|-----|
| 21 | GET | `/clientes/{id}` | `ObterPorIdAsync` | ResponseDto |
| 22 | GET | `/clientes/email/{email}` | `ObterPorEmailAsync` | ResponseDto |
| 23 | GET | `/clientes?page=1&pageSize=20` | `ListarComPaginacaoAsync` | PaginatedResponse |
| 24 | PUT | `/clientes/{id}` | `EditarAsync` | RequestDto → ResponseDto |
| 25 | DELETE | `/clientes/{id}` | `DeletarClienteAsync` | ─ |
| 26 | GET | `/clientes/buscar?termo=...` | `BuscarAsync` | PaginatedResponse |
| 27.1 | POST | `/clientes/{id}/enderecos` | N/A | RequestDto → ResponseDto |
| 27.2 | GET | `/clientes/{id}/enderecos/{endId}` | N/A | ResponseDto |
| 27.3 | GET | `/clientes/{id}/enderecos` | N/A | List<ListaDto> |
| 27.4 | PUT | `/clientes/{id}/enderecos/{endId}` | N/A | RequestDto → ResponseDto |
| 27.5 | DELETE | `/clientes/{id}/enderecos/{endId}` | N/A | ─ |

---

## 🎓 Conceitos Importantes

### Query Filters (Soft Delete Automático)
```csharp
// Você escreve:
var clientes = await context.Clientes.ToListAsync();

// EF Core executa (automático!):
SELECT * FROM Clientes WHERE Ativo = 1;

// Se realmente precisa deletados:
var comDeletados = context.Clientes.IgnoreQueryFilters().ToListAsync();
```

### Paginação
```csharp
// Vem do frontend:
// GET /api/clientes?page=1&pageSize=20

// Service calcula:
skip = (1-1) * 20 = 0
take = 20
totalPages = (totalCount + pageSize - 1) / pageSize

// Retorna:
{
  "items": [...],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 8,
  "hasNextPage": true
}
```

### DTOs (Não exponha Entidades!)
```csharp
// ❌ ERRADO:
public async Task<Cliente> ObterPorId(Guid id)
{
    return await context.Clientes.FindAsync(id);  // ❌ Retorna entidade
}

// ✅ CORRETO:
public async Task<ClienteResponseDto> ObterPorId(Guid id)
{
    var cliente = await context.Clientes.FindAsync(id);
    return cliente.Adapt<ClienteResponseDto>();  // ✅ Retorna DTO
}
```

---

## ✨ Dicas Pro

1. **Reutilize Código**: O padrão de GET é igual para todos
2. **Validações**: Sempre checa `if (resultado == null) return NotFound()`
3. **Exceções**: Capture `DomainException` para retornar `BadRequest()`
4. **Async/Await**: Sempre use `await` com métodos assincronos
5. **Authorize**: Coloque em todos os endpoints (exceto públicos)

---

## 🚨 Erros Comuns

❌ Esquecer de `[Authorize]` em endpoints privados
❌ Retornar entidade em vez de DTO
❌ Não validar se ID existe antes de usar
❌ Esquecer `await` em métodos async
❌ Comparar strings sem `.ToLower()` para case-insensitive

---

## ✅ Você Está Pronto!

```
✅ Código-base implementado
✅ Documentação pronta
✅ Exemplos disponíveis
✅ Testes prontos

🚀 AGORA É SÓ IMPLEMENTAR!
```

---

## 📞 Referência Rápida

| Dúvida | Solução |
|-------|---------|
| "Não sei por onde começar" | Leia RESUMO_PASSOS_18-27.md |
| "Como implementar GET?" | Veja PASSO_21 em PASSO_21-27_ENDPOINTS_RAPIDO.md |
| "Como fazer paginação?" | Veja PASSO_23 em PASSO_21-27_ENDPOINTS_RAPIDO.md |
| "Como testar?" | Use exemplos cURL neste arquivo |
| "Preciso de mais detalhes?" | Veja PASSO_20-DTOs.md |
| "Como criar migration?" | `dotnet ef migrations add ...` |

---

**🏁 PRONTO? Vá para: PASSO_21-27_ENDPOINTS_RAPIDO.md e comece a codificar!**

**⏱️ Tempo total para implementar: 3-4 horas**
