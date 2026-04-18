# 🎯 PASSO 25: Endpoints DELETE - Deletar Cliente (Soft Delete)

## 🎯 Objetivo

Implementar o endpoint **DELETE /api/clientes/{id}** para deletar um cliente. Utilizaremos **soft delete** (marca como `Ativo = false`) em vez de deletar fisicamente do banco de dados. Isso preserva histórico, auditoria e integridade referencial.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        └── ClientesController.cs         ← MODIFICAR (adicionar DeleteAsync)
```

---

## 📚 Conceito

### Hard Delete vs Soft Delete

```text
❌ HARD DELETE (Físico):
DELETE FROM Clientes WHERE ClienteId = '...'
✗ Perde histórico completamente
✗ Quebra relatórios de auditoria
✗ Impossível recuperar dados
✗ Pode quebrar foreign keys

✅ SOFT DELETE (Lógico):
UPDATE Clientes SET Ativo = false WHERE ClienteId = '...'
✓ Mantém dados para auditoria
✓ Permite recuperação (se necessário)
✓ Não quebra relacionamentos
✓ Query filters ocultam registros inativos
✓ Padrão em aplicações enterprise

Este projeto usa SOFT DELETE! 🎯
```

### Query Filters Aplicados Automaticamente

```csharp
// No DbContext (PASSO 10), já foi configurado:
modelBuilder.Entity<Cliente>()
    .HasQueryFilter(c => c.Ativo == true);

modelBuilder.Entity<Endereco>()
    .HasQueryFilter(e => e.Ativo == true);

// Resultado: Todas as queries automáticamente filtram Ativo = true
// Clientes deletados nunca aparecem nas listagens/buscas
// Se precisar incluir, usa: .IgnoreQueryFilters()
```

### Ciclo de Vida de DELETE

```text
1. Cliente HTTP envia:
   DELETE /api/clientes/12345678-1234-1234-1234-123456789012

2. ASP.NET Core:
   → Routing para DeleteAsync(id)
   → Model Binding: id → Guid

3. Controller:
   → Valida ID não vazio
   → Chama Service.DeleteAsync(id)

4. Service:
   → Busca Cliente pelo ID
   → Se não encontrar → NotFoundException → 404
   → Chama cliente.Desativar() (método de domínio)
   → Chama Repository.UpdateAsync(cliente)

5. Repository:
   → _context.Clientes.Update(cliente)  // Marca como Ativo = false
   → await _context.SaveChangesAsync()

6. BD:
   → UPDATE Clientes SET Ativo = 0 WHERE ClienteId = '...'

7. Controller:
   → Retorna 204 No Content (sem body)

8. Cliente recebe:
   Response 204 No Content
   (sem body)
```

### Status HTTP para DELETE

| Código | Situação | Uso |
|--------|----------|-----|
| **204 No Content** | Deletado com sucesso | Padrão RESTful |
| **200 OK** | Deletado + retorna dados | Alternativa |
| **400 Bad Request** | ID inválido | Formato erro |
| **404 Not Found** | Cliente não existe | ID não encontrado |
| **500 Internal Error** | Erro servidor | Exceção |

Usaremos **204 No Content** (padrão RESTful).

---

## 🔍 Detalhes

### Método Desativar na Entidade

```csharp
// Em Cliente.cs (PASSO 05)
public class Cliente
{
    public Guid ClienteId { get; set; }
    public bool Ativo { get; set; } = true;
    // ... outras propriedades ...

    /// <summary>
    /// Marca o cliente como inativo (soft delete)
    /// </summary>
    public void Desativar()
    {
        Ativo = false;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }
}
```

### Lógica de Deleção no Service

```csharp
public async Task DeleteAsync(Guid id)
{
    // 1️⃣ Buscar cliente
    var cliente = await _repository.GetByIdAsync(id);
    if (cliente == null)
        throw new NotFoundException("Cliente", id);

    // 2️⃣ Chamar método de domínio (marca como inativo)
    cliente.Desativar();

    // 3️⃣ Persistir (apenas atualiza Ativo = false)
    await _repository.UpdateAsync(cliente);
}
```

### Comportamento após Soft Delete

```csharp
// ANTES do DELETE:
var cliente = await _repository.GetByIdAsync(id);
// ✅ Encontra cliente com Ativo = true

// DEPOIS do DELETE:
var cliente = await _repository.GetByIdAsync(id);
// ❌ Retorna null (query filter aplicado)

// Para obter cliente deletado (admin):
var clienteDeletado = await _context.Clientes
    .IgnoreQueryFilters()
    .FirstOrDefaultAsync(c => c.ClienteId == id);
// ✅ Encontra com Ativo = false
```

---

## ✅ Resultado Esperado

### Exemplos de Requisição

#### ✅ Sucesso - Deletar Cliente

```bash
curl -X DELETE "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012" \
  -v
```

Response 204 No Content:

```text

HTTP/1.1 204 No Content
Content-Length: 0
```

**Sem body na resposta!**

#### ❌ Erro - ID Inválido

```bash
curl -X DELETE "http://localhost:5000/api/clientes/00000000-0000-0000-0000-000000000000"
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
curl -X DELETE "http://localhost:5000/api/clientes/99999999-9999-9999-9999-999999999999"
```

Response 404 Not Found:

```json
{
  "mensagem": "Cliente com ID '99999999-9999-9999-9999-999999999999' não encontrado",
  "statusCode": 404
}
```

#### ✅ Verificar Soft Delete - Depois de Deletar

```bash
# 1. Buscar cliente que foi deletado
curl -X GET "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012"

Response 404 Not Found:
{
  "mensagem": "Cliente com ID '12345678-1234-1234-1234-123456789012' não encontrado",
  "statusCode": 404
}

# ✅ Cliente não aparece (query filter aplicado)
# Mas os dados ainda estão no BD com Ativo = false
```

---

## 📝 Modificação do Controlador

### Adicionar Método DeleteAsync

```csharp
/// <summary>
/// Deleta um cliente (soft delete - marca como inativo)
/// </summary>
/// <param name="id">ID do cliente a deletar</param>
/// <remarks>
/// Operação de Delete:
/// - Marca o cliente como inativo (Ativo = false)
/// - Não deleta fisicamente do banco de dados
/// - Dados preservados para auditoria e recuperação
/// - Query filters fazem cliente desaparecer de buscas normais
/// 
/// Efeitos colaterais:
/// - Cliente não aparece em GET /api/clientes
/// - Cliente não aparece em GET /api/clientes/{id}
/// - Endereços do cliente também ficam inativos (cascade)
/// - Histórico permanece no banco de dados
/// 
/// Validações:
/// - ID não pode ser vazio
/// - Cliente deve existir
/// 
/// Respostas:
/// - 204 No Content: Deletado com sucesso (sem body)
/// - 400 Bad Request: ID inválido
/// - 404 Not Found: Cliente não existe
/// </remarks>
/// <response code="204">Cliente deletado com sucesso (sem conteúdo)</response>
/// <response code="400">ID inválido</response>
/// <response code="404">Cliente não encontrado</response>
/// <example>
/// DELETE /api/clientes/12345678-1234-1234-1234-123456789012
/// 
/// Response 204 No Content
/// (sem body)
/// 
/// Após deletar:
/// - GET /api/clientes/{id} retorna 404
/// - Cliente não aparece em GET /api/clientes
/// - Dados permanecem no BD para auditoria
/// </example>
[HttpDelete("{id}")]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<IActionResult> DeleteAsync(Guid id)
{
    // ✅ Validar ID
    if (id == Guid.Empty)
        return BadRequest(new { mensagem = "ID não pode ser vazio" });

    try
    {
        // ✅ Chamar serviço (valida cliente existe)
        await _service.DeleteAsync(id);

        // ✅ Retornar 204 No Content
        return NoContent();
    }
    catch (NotFoundException)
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
    Task<ClienteResponse> UpdateAsync(Guid id, AtualizarClienteRequest request);

    // NOVO - Deletar (Soft Delete)
    Task DeleteAsync(Guid id);
}
```

---

## 🧪 Teste Prático

### Via cURL - Ciclo Completo

```bash
# 1. Criar cliente
CLIENTE_ID=$(curl -s -X POST "http://localhost:5000/api/clientes" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "teste.delete@example.com",
    "cpf": "123.456.789-00"
  }' | jq -r '.id')

echo "Cliente criado: $CLIENTE_ID"

# 2. Verificar que existe (GET)
curl -X GET "http://localhost:5000/api/clientes/$CLIENTE_ID"
# ✅ Retorna 200 OK com dados

# 3. Listar (cliente deve aparecer)
curl -X GET "http://localhost:5000/api/clientes?pageSize=100" | jq '.data | length'
# ✅ Conta deve incluir o novo cliente

# 4. Deletar
curl -X DELETE "http://localhost:5000/api/clientes/$CLIENTE_ID" -v
# ✅ Retorna 204 No Content

# 5. Verificar que desapareceu (GET)
curl -X GET "http://localhost:5000/api/clientes/$CLIENTE_ID"
# ❌ Retorna 404 Not Found

# 6. Listar (cliente não deve aparecer)
curl -X GET "http://localhost:5000/api/clientes?pageSize=100" | jq '.data | length'
# ✅ Conta diminuiu em 1

# 7. Tentar deletar novamente
curl -X DELETE "http://localhost:5000/api/clientes/$CLIENTE_ID"
# ❌ Retorna 404 Not Found (já estava deletado)
```

### Via Scalar/Swagger

1. Acessar <http://localhost:5000/scalar>
2. Criar um cliente via POST
3. Copiar o ID do cliente
4. Procurar `DELETE /api/clientes/{id}`
5. Clicar "Try it out"
6. Informar ID
7. Clique "Send"
8. Observe resposta 204 (sem body)
9. Tentar GET no mesmo ID
10. Observe 404 (cliente desapareceu)

---

## 💡 Por que Soft Delete?

1. **Auditoria**: Mantém histórico completo de dados
2. **Recuperação**: Pode reativar cliente se necessário
3. **Integridade**: Não quebra foreign keys em endereços
4. **Conformidade**: LGPD/GDPR permite retenção com flagging
5. **Relatórios**: Análises históricas funcionam normalmente
6. **Padrão Enterprise**: Usado em 99% das aplicações sérias

---

## 📋 Checklist de Implementação

- ✅ Método `DeleteAsync(Guid id)` adicionado
- ✅ HTTP Verb: `[HttpDelete("{id}")]`
- ✅ Validação ID não vazio
- ✅ Retorna 204 No Content (sem body)
- ✅ ProducesResponseType documentado (204, 400, 404)
- ✅ XML documentation completa com exemplo
- ✅ Soft delete implementado (Ativo = false)
- ✅ Query filters ocultam cliente deletado
- ✅ Exceções lançadas são capturadas pelo middleware

---

## ⚠️ Notas Importantes

### 1. Soft Delete vs Hard Delete

Se precisar de hard delete (físico) no futuro:

```csharp
// Hard delete (não recomendado)
public async Task DeletePermanentlyAsync(Guid id)
{
    var cliente = await _repository.GetByIdAsync(id);
    if (cliente == null)
        throw new NotFoundException("Cliente", id);

    // ⚠️ Cuidado: Deleta fisicamente
    _context.Clientes.Remove(cliente);
    await _context.SaveChangesAsync();
}
```

### 2. Cascata de Soft Delete

```csharp
// Quando Cliente é deletado, Endereços também ficam inativos?
// Depende da configuração no EF Core (PASSO 08)

// Se configurado com cascade:
// Cliente.Desativar() → Endereços também.Desativar()

// Se não configurado:
// Endereços permanecem Ativo = true
```

### 3. Recuperar Cliente Deletado (Admin Only)

Para admins recuperarem cliente:

```csharp
[HttpPost("{id}/reativar")]
public async Task<ActionResult<ClienteResponse>> ReativarAsync(Guid id)
{
    // ✅ Buscar com IgnoreQueryFilters para incluir inativos
    var cliente = await _context.Clientes
        .IgnoreQueryFilters()
        .FirstOrDefaultAsync(c => c.ClienteId == id);

    if (cliente == null)
        throw new NotFoundException("Cliente", id);

    // ✅ Marcar como ativo
    cliente.Ativo = true;
    cliente.DataUltimaAtualizacao = DateTime.UtcNow;

    await _context.SaveChangesAsync();
    return Ok(MapToResponse(cliente));
}
```

---

## 📊 CRUD Completo

```text
✅ CREATE: POST /api/clientes
✅ READ:   GET /api/clientes/{id}
✅ UPDATE: PUT /api/clientes/{id}
✅ DELETE: DELETE /api/clientes/{id}  (ESTE PASSO)

Endpoints até Agora:
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (paginação)
✅ PASSO 21: GET /api/clientes/filtrados (filtros)
✅ PASSO 22: Validações Global
✅ PASSO 23: POST /api/clientes
✅ PASSO 24: PUT /api/clientes/{id}
✅ PASSO 25: DELETE /api/clientes/{id}               (ESTE PASSO)
⏳ PASSO 26: Endpoints Endereco (GET/POST/PUT/DELETE)
⏳ PASSO 27: Tratamento Avançado
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 26: Endpoints para Endereco

Implementar CRUD para endereços de clientes:

- GET /api/clientes/{clienteId}/enderecos
- POST /api/clientes/{clienteId}/enderecos
- PUT /api/clientes/{clienteId}/enderecos/{id}
- DELETE /api/clientes/{clienteId}/enderecos/{id}

### ➡️ PASSO 27: Tratamento Avançado

Buscas complexas, includes de relacionamentos, etc.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 25 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 5 (Endpoints POST/PUT/DELETE): 3/5 arquivos ✅ (POST + PUT + DELETE)

**CRUD COMPLETO IMPLEMENTADO! 🎉**
