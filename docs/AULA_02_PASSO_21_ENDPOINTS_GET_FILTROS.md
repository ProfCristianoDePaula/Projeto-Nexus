# 🎯 PASSO 21: Endpoints GET - Filtros e Busca Avançada

## 🎯 Objetivo

Adicionar endpoints GET com **query parameters para filtros avançados**. Permitir buscar clientes por role, email (partial search), e combinar múltiplos filtros simultâneos.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        └── ClientesController.cs         ← MODIFICAR (adicionar GetFiltered)
```

---

## 📚 Conceito

### Query Parameters para Filtros

```text
GET /api/clientes?role=Cliente
  → Retorna apenas clientes com role "Cliente"

GET /api/clientes?role=Cliente&page=1&pageSize=20
  → Filtra por role + paginação

GET /api/clientes?search=joao&page=1
  → Busca por email contendo "joao" + paginação

GET /api/clientes?search=@gmail&role=Gerente&page=1
  → Combina: email contém "@gmail" E role é "Gerente"
```

### Filtros Suportados

| Parâmetro | Tipo | Descrição | Opcional |
|-----------|------|-----------|----------|
| **search** | string | Busca parcial no email (case-insensitive) | ✅ Sim |
| **role** | string | Filtro exato: "Cliente", "Gerente", "Admin" | ✅ Sim |
| **page** | int | Número da página (padrão: 1) | ✅ Sim |
| **pageSize** | int | Itens por página (padrão: 20, máx: 100) | ✅ Sim |

### Exemplos de Casos de Uso

```text
1. Admin busca gerentes:
   GET /api/clientes?role=Gerente

2. Buscar cliente por email parcial:
   GET /api/clientes?search=maria

3. Buscar com paginação:
   GET /api/clientes?page=2&pageSize=50

4. Combinar múltiplos filtros:
   GET /api/clientes?role=Cliente&search=@gmail.com&page=1&pageSize=10

5. Listar com padrões:
   GET /api/clientes
   (implícito: role=*, search=*, page=1, pageSize=20)
```

---

## 🔍 Detalhes

### Implementação de Filtros

```csharp
public async Task<ActionResult<PaginatedResponse<ClienteLista>>> GetFiltered(
    [FromQuery] string search = null,
    [FromQuery] string role = null,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    // ✅ Normalizar entrada
    search = search?.Trim().ToLower();  // Minúscula para case-insensitive
    role = role?.Trim();

    // ✅ Validar paginação
    if (page < 1) page = 1;
    if (pageSize < 1) pageSize = 20;
    else if (pageSize > 100) pageSize = 100;

    // ✅ Passar para service
    var (clientes, total) = await _service.GetFilteredAsync(
        search: search,
        role: role,
        skip: (page - 1) * pageSize,
        pageSize: pageSize
    );

    // ✅ Montar resposta paginada
    var response = new PaginatedResponse<ClienteLista>(
        page: page,
        pageSize: pageSize,
        totalItems: total,
        data: clientes.ToList()
    );

    return Ok(response);
}
```

### Lógica de Filtro no Repository

```csharp
public async Task<(IEnumerable<ClienteLista>, int)> GetFilteredAsync(
    string search,
    string role,
    int skip,
    int pageSize)
{
    // ✅ Query base (já com query filter de soft delete)
    IQueryable<Cliente> query = _context.Clientes;

    // ✅ Aplicar filtro de search (email LIKE)
    if (!string.IsNullOrEmpty(search))
    {
        query = query.Where(c => c.Email.Valor.ToLower().Contains(search.ToLower()));
    }

    // ✅ Aplicar filtro de role (enum)
    if (!string.IsNullOrEmpty(role))
    {
        if (Enum.TryParse<Role>(role, ignoreCase: true, out var parsedRole))
        {
            query = query.Where(c => c.Role == parsedRole);
        }
        // Se role inválido, ignora (não retorna erro, apenas sem resultado)
    }

    // ✅ Contar total ANTES de paginar
    int total = await query.CountAsync();

    // ✅ Paginar
    var clientes = await query
        .OrderBy(c => c.Email.Valor)
        .Skip(skip)
        .Take(pageSize)
        .Select(c => new ClienteLista
        {
            Id = c.ClienteId,
            Email = c.Email.Valor,
            Cpf = c.Cpf.FormatarComMascara(),
            Role = c.Role.ToString()
        })
        .ToListAsync();

    return (clientes, total);
}
```

### Tratamento de Role Inválido

```csharp
// Opção 1: Ignorar role inválido (retorna sem filtro)
if (Enum.TryParse<Role>(role, ignoreCase: true, out var parsedRole))
{
    query = query.Where(c => c.Role == parsedRole);
}
// Se role é inválido, continua sem filtrar

// Opção 2: Retornar erro
if (!Enum.TryParse<Role>(role, ignoreCase: true, out var parsedRole))
{
    return BadRequest(new { mensagem = "Role inválido" });
}
```

---

## ✅ Resultado Esperado

### Exemplos de Requisição e Resposta

#### ✅ Filtro por Role

```bash
curl -X GET "http://localhost:5000/api/clientes?role=Gerente&page=1&pageSize=10"
```

Response 200:

```json
{
  "page": 1,
  "pageSize": 10,
  "totalItems": 5,
  "totalPages": 1,
  "hasNextPage": false,
  "hasPreviousPage": false,
  "data": [
    {
      "id": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "email": "gerente1@example.com",
      "cpf": "111.111.111-11",
      "role": "Gerente"
    },
    {
      "id": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      "email": "gerente2@example.com",
      "cpf": "222.222.222-22",
      "role": "Gerente"
    }
  ]
}
```

#### ✅ Busca por Email Parcial

```bash
curl -X GET "http://localhost:5000/api/clientes?search=joao&pageSize=5"
```

Response 200:

```json
{
  "page": 1,
  "pageSize": 5,
  "totalItems": 3,
  "totalPages": 1,
  "hasNextPage": false,
  "hasPreviousPage": false,
  "data": [
    {
      "id": "12345678-1234-1234-1234-123456789012",
      "email": "joao@example.com",
      "cpf": "123.456.789-00",
      "role": "Cliente"
    },
    {
      "id": "87654321-4321-4321-4321-210987654321",
      "email": "joao.silva@corp.com",
      "cpf": "987.654.321-00",
      "role": "Cliente"
    },
    {
      "id": "11111111-2222-2222-2222-222222222222",
      "email": "sjoao@example.br",
      "cpf": "111.222.333-44",
      "role": "Cliente"
    }
  ]
}
```

#### ✅ Combinando Filtros

```bash
curl -X GET "http://localhost:5000/api/clientes?search=@gmail&role=Cliente&page=1&pageSize=20"
```

Response 200:

```json
{
  "page": 1,
  "pageSize": 20,
  "totalItems": 12,
  "totalPages": 1,
  "hasNextPage": false,
  "hasPreviousPage": false,
  "data": [
    // 12 clientes com email contendo "@gmail" e role "Cliente"
  ]
}
```

#### ✅ Role Inválido (Ignorado)

```bash
curl -X GET "http://localhost:5000/api/clientes?role=SuperAdmin"
```

Response 200:

```json
{
  "page": 1,
  "pageSize": 20,
  "totalItems": 47,
  "totalPages": 3,
  "hasNextPage": true,
  "hasPreviousPage": false,
  "data": [
    // Retorna todos (role inválido é ignorado)
  ]
}
```

---

## 📝 Modificação do Controlador

### Adicionar Método GetFiltered

```csharp
/// <summary>
/// Lista clientes com filtros avançados e paginação
/// </summary>
/// <param name="search">Busca parcial no email (case-insensitive)</param>
/// <param name="role">Filtro exato por role: "Cliente", "Gerente", "Admin"</param>
/// <param name="page">Número da página (padrão: 1)</param>
/// <param name="pageSize">Itens por página (padrão: 20, máx: 100)</param>
/// <returns>Página de clientes filtrados com metadados</returns>
/// <remarks>
/// Query Parameters:
/// - search: string parcial para buscar em email
/// - role: uma de "Cliente", "Gerente", "Admin"
/// - page: número da página (1-based)
/// - pageSize: itens por página (1-100)
/// 
/// Exemplos:
/// - GET /api/clientes?role=Cliente
/// - GET /api/clientes?search=joao&page=2
/// - GET /api/clientes?search=@gmail&role=Cliente&pageSize=50
/// 
/// Notas:
/// - Todos os parâmetros são opcionais
/// - search é case-insensitive
/// - role inválido é ignorado (não retorna erro)
/// - Paginação padrão: page=1, pageSize=20
/// </remarks>
/// <response code="200">Filtro realizado com sucesso</response>
/// <example>
/// GET /api/clientes?role=Gerente&pageSize=10
/// 
/// Response 200 OK:
/// {
///   "page": 1,
///   "pageSize": 10,
///   "totalItems": 3,
///   "totalPages": 1,
///   "hasNextPage": false,
///   "hasPreviousPage": false,
///   "data": [
///     { "id": "...", "email": "gerente1@...", "cpf": "...", "role": "Gerente" },
///     { "id": "...", "email": "gerente2@...", "cpf": "...", "role": "Gerente" },
///     { "id": "...", "email": "gerente3@...", "cpf": "...", "role": "Gerente" }
///   ]
/// }
/// </example>
[HttpGet("filtrados")]
[ProducesResponseType(typeof(PaginatedResponse<ClienteLista>), StatusCodes.Status200OK)]
public async Task<ActionResult<PaginatedResponse<ClienteLista>>> GetFiltered(
    [FromQuery] string search = null,
    [FromQuery] string role = null,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    // ✅ Normalizar entrada
    search = search?.Trim().ToLower();
    role = role?.Trim();

    // ✅ Validar paginação
    if (page < 1)
        page = 1;

    if (pageSize < 1)
        pageSize = 20;
    else if (pageSize > 100)
        pageSize = 100;

    try
    {
        // ✅ Cálculo de skip
        int skip = (page - 1) * pageSize;

        // ✅ Buscar com filtros
        var (clientes, total) = await _service.GetFilteredAsync(
            search: search,
            role: role,
            skip: skip,
            pageSize: pageSize
        );

        // ✅ Montar resposta
        var response = new PaginatedResponse<ClienteLista>(
            page: page,
            pageSize: pageSize,
            totalItems: total,
            data: clientes.ToList()
        );

        return Ok(response);
    }
    catch (Exception ex)
    {
        // ❌ Erro interno
        return StatusCode(StatusCodes.Status500InternalServerError,
            new { mensagem = "Erro ao filtrar clientes", erro = ex.Message });
    }
}
```

### Alternativa: Adicionar filtros ao GetAll

```csharp
// Opção: Colocar filtros no endpoint /api/clientes (sem /filtrados)
[HttpGet]
public async Task<ActionResult<PaginatedResponse<ClienteLista>>> GetAll(
    [FromQuery] string search = null,
    [FromQuery] string role = null,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    // ... mesmo código acima ...
    // Diferença: Route é [HttpGet] em vez de [HttpGet("filtrados")]
}

// Resultado: GET /api/clientes?role=Cliente (sem "filtrados")
```

---

## 📦 Modificação de IClienteService

```csharp
public interface IClienteService
{
    // ... métodos existentes ...

    /// <summary>
    /// Busca clientes com filtros opcionais
    /// </summary>
    Task<(IEnumerable<ClienteLista>, int)> GetFilteredAsync(
        string search = null,
        string role = null,
        int skip = 0,
        int pageSize = 20);
}
```

---

## 💡 Por que?

1. **Flexibilidade**: Múltiplos critérios de busca em uma requisição
2. **Performance**: Filtro no banco de dados (não em memória)
3. **UX**: Busca parcial é mais natural para usuários
4. **Segurança**: Validação de enum antes de usar
5. **Escalabilidade**: Índices no BD otimizam filtros comuns

---

## 📋 Checklist de Implementação

- ✅ Método `GetFiltered` adicionado ao controlador
- ✅ Query parameters: search, role, page, pageSize
- ✅ Route: `[HttpGet("filtrados")]` ou adaptado para `/api/clientes`
- ✅ Validação: search normalizado (trim, lowercase)
- ✅ Validação: role validado contra enum
- ✅ Validação: paginação (page >= 1, pageSize 1-100)
- ✅ Retorno: PaginatedResponse<ClienteLista>
- ✅ XML documentation completa
- ✅ ProducesResponseType documentado
- ✅ Try-catch com tratamento de erro 500

---

## 🧪 Teste Prático

### Via cURL

```bash
# 1. Filtrar por role
curl -X GET "http://localhost:5000/api/clientes/filtrados?role=Gerente"

# 2. Buscar no email
curl -X GET "http://localhost:5000/api/clientes/filtrados?search=joao"

# 3. Combinar filtros com paginação
curl -X GET "http://localhost:5000/api/clientes/filtrados?search=@gmail&role=Cliente&page=1&pageSize=10"

# 4. Apenas paginação sem filtros
curl -X GET "http://localhost:5000/api/clientes/filtrados?page=2&pageSize=50"
```

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (com paginação)
✅ PASSO 21: GET /api/clientes/filtrados (com filtros)  (ESTE PASSO)
⏳ PASSO 22: Validações e Tratamento Global
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 22: Validações Centralizadas e Exception Handlers

Criar middleware para tratamento global de exceções e validação de entrada unificada.

### ➡️ BLOCO 5: Endpoints POST/PUT/DELETE

Implementar criação, atualização e deleção de clientes.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 21 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 4 (Endpoints): 4/5 arquivos ✅ (GetById + GetByEmail + GetAll + GetFiltered)
