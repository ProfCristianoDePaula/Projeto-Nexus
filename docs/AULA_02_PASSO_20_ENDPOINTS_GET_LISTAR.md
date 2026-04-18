# 🎯 PASSO 20: Endpoints GET - Listar Todos com Paginação

## 🎯 Objetivo

Adicionar o endpoint **GET /api/clientes** para listar todos os clientes com **suporte a paginação**. Este endpoint retorna `ClienteLista` (versão simplificada) em vez de `ClienteResponse` para otimizar tráfego de rede em listas grandes.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
├── Api/
│   └── Controllers/
│       └── ClientesController.cs         ← MODIFICAR (adicionar GetAll)
│
└── Application/
    ├── DTOs/
    │   └── PaginatedResponse.cs          ← CRIAR (wrapper de paginação)
    │
    └── ViewModels/ (opcional)
        └── PaginationParams.cs           ← CRIAR (parâmetros paginação)
```

---

## 📚 Conceito

### O Problema: Listas Grandes

```text
Cenário sem paginação:
GET /api/clientes
  ↓
1.000 clientes no BD
  ↓
Retorna todos em um JSON gigante
  ↓
Network timeout ❌
  ↓
Cliente recebe 50MB de dados ❌
  ↓
Interface congela ❌

Cenário com paginação:
GET /api/clientes?page=1&pageSize=20
  ↓
Repository filtra: SKIP(0).TAKE(20)
  ↓
Retorna 20 clientes + metadados
  ↓
~50KB de dados ✅
  ↓
Cliente recebe rápido ✅
  ↓
Interface responsiva ✅
```

### Padrão de Paginação

```text
Query String: ?page=2&pageSize=20

Parâmetros:
- page: número da página (1-based, não 0-based!)
- pageSize: registros por página (padrão: 20, máx: 100)

Exemplo:
GET /api/clientes?page=1&pageSize=10
  ↓ Equivale a:
  ↓ SKIP((1-1) * 10) = SKIP(0)
  ↓ TAKE(10)
  ↓ Retorna registros 1-10

GET /api/clientes?page=2&pageSize=10
  ↓ Equivale a:
  ↓ SKIP((2-1) * 10) = SKIP(10)
  ↓ TAKE(10)
  ↓ Retorna registros 11-20
```

### Response Paginado

```json
{
  "page": 1,
  "pageSize": 20,
  "totalItems": 250,
  "totalPages": 13,
  "hasNextPage": true,
  "hasPreviousPage": false,
  "data": [
    { "id": "...", "email": "...", "cpf": "...", "role": "..." },
    { "id": "...", "email": "...", "cpf": "...", "role": "..." },
    // ... 18 itens mais ...
  ]
}
```

---

## 🔍 Detalhes

### DTO: PaginatedResponse<T>

```csharp
public class PaginatedResponse<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
    public List<T> Data { get; set; }
}
```

### QueryString Parsing

```csharp
[HttpGet]
public async Task<ActionResult<PaginatedResponse<ClienteLista>>> GetAll(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    // ✅ Validações
    if (page < 1)
        page = 1;  // Padrão se negativo

    if (pageSize < 1 || pageSize > 100)
        pageSize = 20;  // Limitar máximo

    // Cálculo de skip
    int skip = (page - 1) * pageSize;

    // ✅ Buscar com paginação
    var (clientes, total) = await _service.GetAllAsync(skip, pageSize);

    // ✅ Calcular metadados
    var response = new PaginatedResponse<ClienteLista>
    {
        Page = page,
        PageSize = pageSize,
        TotalItems = total,
        TotalPages = (total + pageSize - 1) / pageSize,  // Arredondar para cima
        HasNextPage = (page * pageSize) < total,
        HasPreviousPage = page > 1,
        Data = clientes.ToList()
    };

    return Ok(response);
}
```

### Cálculo de TotalPages

```csharp
// Fórmula: ceiling division
int totalPages = (totalItems + pageSize - 1) / pageSize;

// Exemplos:
// totalItems=100, pageSize=20 → (100+19)/20 = 119/20 = 5 ✅
// totalItems=95, pageSize=20 → (95+19)/20 = 114/20 = 5 ✅
// totalItems=100, pageSize=100 → (100+99)/100 = 199/100 = 1 ✅
// totalItems=101, pageSize=100 → (101+99)/100 = 200/100 = 2 ✅
```

---

## ✅ Resultado Esperado

### Exemplos de Requisição

#### ✅ Padrão (Page 1, Size 20)

```bash
curl -X GET "http://localhost:5000/api/clientes" \
  -H "Accept: application/json"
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
    {
      "id": "12345678-1234-1234-1234-123456789012",
      "email": "joao@example.com",
      "cpf": "123.456.789-00",
      "role": "Cliente"
    },
    // ... 19 itens mais ...
  ]
}
```

#### ✅ Página 2 com 10 itens por página

```bash
curl -X GET "http://localhost:5000/api/clientes?page=2&pageSize=10" \
  -H "Accept: application/json"
```

Response 200:

```json
{
  "page": 2,
  "pageSize": 10,
  "totalItems": 47,
  "totalPages": 5,
  "hasNextPage": true,
  "hasPreviousPage": true,
  "data": [
    // Itens 11-20 ...
  ]
}
```

#### ✅ Última página

```bash
curl -X GET "http://localhost:5000/api/clientes?page=5&pageSize=10" \
  -H "Accept: application/json"
```

Response 200:

```json
{
  "page": 5,
  "pageSize": 10,
  "totalItems": 47,
  "totalPages": 5,
  "hasNextPage": false,
  "hasPreviousPage": true,
  "data": [
    // Itens 41-47 ...
  ]
}
```

#### ⚠️ Página além do limite

```bash
curl -X GET "http://localhost:5000/api/clientes?page=10&pageSize=10"
```

Response 200 (com array vazio):

```json
{
  "page": 10,
  "pageSize": 10,
  "totalItems": 47,
  "totalPages": 5,
  "hasNextPage": false,
  "hasPreviousPage": true,
  "data": []
}
```

---

## 📝 Arquivos Completos

### 1. PaginatedResponse.cs

```csharp
using System;
using System.Collections.Generic;

namespace NexusEcommerce.Application.DTOs
{
    /// <summary>
    /// Wrapper genérico para respostas paginadas
    /// 
    /// Usado em operações que retornam listas grandes
    /// Inclui metadados para facilitar navegação cliente-side
    /// 
    /// Exemplo:
    /// GET /api/clientes?page=1&pageSize=20
    /// Response: PaginatedResponse<ClienteLista>
    /// </summary>
    /// <typeparam name="T">Tipo de DTO contido na lista (ex: ClienteLista)</typeparam>
    public class PaginatedResponse<T>
    {
        /// <summary>
        /// Número da página atual (1-based)
        /// </summary>
        /// <example>1</example>
        public int Page { get; set; }

        /// <summary>
        /// Quantidade de itens por página
        /// </summary>
        /// <example>20</example>
        public int PageSize { get; set; }

        /// <summary>
        /// Total de itens no banco de dados (antes da paginação)
        /// </summary>
        /// <example>150</example>
        public int TotalItems { get; set; }

        /// <summary>
        /// Número total de páginas
        /// Calculado como: ceil(TotalItems / PageSize)
        /// </summary>
        /// <example>8</example>
        public int TotalPages { get; set; }

        /// <summary>
        /// Indica se existe próxima página
        /// True se (Page * PageSize) < TotalItems
        /// </summary>
        /// <example>true</example>
        public bool HasNextPage { get; set; }

        /// <summary>
        /// Indica se existe página anterior
        /// True se Page > 1
        /// </summary>
        /// <example>false</example>
        public bool HasPreviousPage { get; set; }

        /// <summary>
        /// Dados da página atual
        /// Contém PageSize itens (ou menos na última página)
        /// </summary>
        public List<T> Data { get; set; } = new List<T>();

        /// <summary>
        /// Construtor padrão
        /// </summary>
        public PaginatedResponse()
        {
        }

        /// <summary>
        /// Construtor com inicialização de metadados
        /// </summary>
        public PaginatedResponse(
            int page,
            int pageSize,
            int totalItems,
            List<T> data)
        {
            Page = page;
            PageSize = pageSize;
            TotalItems = totalItems;
            Data = data;

            // Calcular valores derivados
            TotalPages = (totalItems + pageSize - 1) / pageSize;
            HasNextPage = (page * pageSize) < totalItems;
            HasPreviousPage = page > 1;
        }
    }
}
```

### 2. Adicionar GetAll ao Controlador

```csharp
/// <summary>
/// Lista todos os clientes com paginação
/// </summary>
/// <param name="page">Número da página (padrão: 1)</param>
/// <param name="pageSize">Itens por página (padrão: 20, máx: 100)</param>
/// <returns>Página de clientes com metadados</returns>
/// <remarks>
/// Exemplo de requisição:
/// 
///     GET /api/clientes?page=1&pageSize=20
/// 
/// Validações:
/// - page deve ser >= 1
/// - pageSize deve estar entre 1 e 100
/// - Se inválido, usa valores padrão
/// 
/// Resposta contém:
/// - Data: lista de ClienteLista
/// - Page, PageSize: parâmetros usados
/// - TotalItems: total de registros no BD
/// - TotalPages: páginas disponíveis
/// - HasNextPage, HasPreviousPage: booleanos navegação
/// </remarks>
/// <response code="200">Lista com sucesso</response>
/// <example>
/// GET /api/clientes?page=1&pageSize=10
/// 
/// Response 200 OK:
/// {
///   "page": 1,
///   "pageSize": 10,
///   "totalItems": 47,
///   "totalPages": 5,
///   "hasNextPage": true,
///   "hasPreviousPage": false,
///   "data": [
///     { "id": "...", "email": "...", "cpf": "...", "role": "..." },
///     // ... 9 itens mais ...
///   ]
/// }
/// </example>
[HttpGet]
[ProducesResponseType(typeof(PaginatedResponse<ClienteLista>), StatusCodes.Status200OK)]
public async Task<ActionResult<PaginatedResponse<ClienteLista>>> GetAll(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    // ✅ Validar e corrigir parâmetros
    if (page < 1)
        page = 1;

    if (pageSize < 1)
        pageSize = 20;
    else if (pageSize > 100)
        pageSize = 100;  // Limitar máximo

    try
    {
        // ✅ Cálculo de skip
        int skip = (page - 1) * pageSize;

        // ✅ Buscar dados paginados
        var (clientes, total) = await _service.GetAllAsync(skip, pageSize);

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
            new { mensagem = "Erro ao listar clientes", erro = ex.Message });
    }
}
```

---

## 📚 Modificação do IClienteService

Expandir interface para incluir paginação:

```csharp
public interface IClienteService
{
    // Existentes
    Task<ClienteResponse> GetByIdAsync(Guid id);
    Task<ClienteResponse> GetByEmailAsync(string email);

    // NOVO - com paginação
    Task<(IEnumerable<ClienteLista>, int)> GetAllAsync(int skip, int pageSize);

    // ... outros métodos ...
}
```

---

## 💡 Por que?

1. **Performance**: Não carrega todas as 1000+ linhas na memória
2. **UX**: Interface responsiva com dados carregando gradualmente
3. **Banda**: Reduz consumo de rede em aplicações mobile
4. **Escalabilidade**: Suporta crescimento de dados sem degradação
5. **Padrão**: Paginação é padrão em APIs REST modernas

---

## 📋 Checklist de Implementação

- ✅ DTO `PaginatedResponse<T>` criado
- ✅ Propriedades: Page, PageSize, TotalItems, TotalPages, HasNextPage, HasPreviousPage, Data
- ✅ Método `GetAll(page, pageSize)` adicionado ao controlador
- ✅ Route: `[HttpGet]` (sem parâmetros)
- ✅ Validações: page >= 1, pageSize 1-100
- ✅ Cálculo correto de skip: (page - 1) * pageSize
- ✅ Cálculo correto de TotalPages (ceiling division)
- ✅ XML documentation completa
- ✅ ProducesResponseType documentado
- ✅ Try-catch com tratamento de erro 500

---

## 🧪 Teste Prático

### Via cURL

```bash
# 1. Listar com padrões (page=1, pageSize=20)
curl -X GET "http://localhost:5000/api/clientes"

# 2. Página 2 com 10 itens
curl -X GET "http://localhost:5000/api/clientes?page=2&pageSize=10"

# 3. PageSize grande (será limitado a 100)
curl -X GET "http://localhost:5000/api/clientes?pageSize=500"

# 4. Página inválida (negativa, será ajustada)
curl -X GET "http://localhost:5000/api/clientes?page=-5"
```

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (com paginação)  (ESTE PASSO)
⏳ PASSO 21: GET /api/clientes com filtros
⏳ PASSO 22: Validações e Tratamento
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 21: Query Parameters para Filtros

Expandir GetAll com filtros por role, email search, status, etc.

### ➡️ PASSO 22: Validações Centralizadas e Exception Handlers

Criar middleware para tratamento global de exceções.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 20 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 4 (Endpoints): 3/5 arquivos ✅ (GetById + GetByEmail + GetAll com Paginação)
