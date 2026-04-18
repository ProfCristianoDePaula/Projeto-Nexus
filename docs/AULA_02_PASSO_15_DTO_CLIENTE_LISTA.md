# 🎯 PASSO 15: Data Transfer Object - ClienteLista

## 🎯 Objetivo

Criar o DTO `ClienteLista` - uma versão simplificada de `ClienteResponse` usada para retornar listas de clientes em endpoints de listagem. Este DTO otimiza a resposta removendo campos desnecessários para operações de listagem em massa.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Application/
    └── DTOs/
        └── ClienteLista.cs          ← CRIAR (DTO simplificado)
```

---

## 📚 Conceito

### O que é ClienteLista?

`ClienteLista` é uma versão **reduzida** de `ClienteResponse`, otimizada para listagens:

```text
┌──────────────────────────────────────┐
│    GET /api/clientes (lista)         │
├──────────────────────────────────────┤
│  [                                   │
│    { Id, Email, Cpf, Role },         │  ← ClienteLista (dados essenciais)
│    { Id, Email, Cpf, Role },         │
│    { Id, Email, Cpf, Role }          │
│  ]                                   │
│  (sem timestamps para evitar ruído)  │
└──────────────────────────────────────┘

┌──────────────────────────────────────┐
│    GET /api/clientes/{id} (detalhe)  │
├──────────────────────────────────────┤
│  {                                   │
│    Id, Email, Cpf, Role,             │  ← ClienteResponse (dados completos)
│    DataCriacao, DataUltimaAtualizacao│
│  }                                   │
└──────────────────────────────────────┘
```

### Por que ClienteLista é diferente de ClienteResponse?

| Propriedade | ClienteLista | ClienteResponse |
|-------------|-------------|-----------------|
| **Id** | ✅ Sim | ✅ Sim |
| **Email** | ✅ Sim | ✅ Sim |
| **Cpf** | ✅ Sim | ✅ Sim |
| **Role** | ✅ Sim | ✅ Sim |
| **DataCriacao** | ❌ Não | ✅ Sim |
| **DataUltimaAtualizacao** | ❌ Não | ✅ Sim |

**Vantagens:**

- Payload menor em listagens com muitos registros
- Reduz consumo de banda
- Resposta mais rápida
- Mantém informações essenciais para identificação

---

## 🔍 Detalhes

### Quando Usar

```csharp
// ✅ USE ClienteLista para:
GET /api/clientes                      // Lista todos os clientes
GET /api/clientes?role=Cliente         // Filtra clientes por role
GET /api/clientes?page=1&pageSize=10   // Paginação

Response: List<ClienteLista>


// ✅ USE ClienteResponse para:
GET /api/clientes/{id}                 // Detalhe de um cliente específico
POST /api/clientes                     // Retorna cliente criado

Response: ClienteResponse
```

### Estrutura de ClienteLista

```csharp
public class ClienteLista
{
    public Guid Id { get; set; }
    public string Email { get; set; }
    public string Cpf { get; set; }      // Formatado: "123.456.789-00"
    public string Role { get; set; }     // "Cliente", "Gerente", "Admin"
}
```

---

## ✅ Resultado Esperado

### Uso em Controlador

```csharp
[ApiController]
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    private readonly ClienteService _service;

    public ClientesController(ClienteService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lista todos os clientes ativos
    /// </summary>
    /// <returns>
    /// 200 OK com lista de ClienteLista
    /// </returns>
    /// <example>
    /// GET /api/clientes
    /// Response:
    /// [
    ///   {
    ///     "id": "12345678-1234-1234-1234-123456789012",
    ///     "email": "joao@example.com",
    ///     "cpf": "123.456.789-00",
    ///     "role": "Cliente"
    ///   },
    ///   {
    ///     "id": "87654321-4321-4321-4321-210987654321",
    ///     "email": "maria@example.com",
    ///     "cpf": "987.654.321-00",
    ///     "role": "Cliente"
    ///   }
    /// ]
    /// </example>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ClienteLista>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ClienteLista>>> GetAll()
    {
        var clientes = await _service.ListarTodosAsync();
        return Ok(clientes);  // Lista de ClienteLista
    }

    /// <summary>
    /// Busca um cliente específico por ID
    /// </summary>
    /// <returns>
    /// 200 OK com ClienteResponse
    /// </returns>
    /// <example>
    /// GET /api/clientes/12345678-1234-1234-1234-123456789012
    /// Response:
    /// {
    ///   "id": "12345678-1234-1234-1234-123456789012",
    ///   "email": "joao@example.com",
    ///   "cpf": "123.456.789-00",
    ///   "role": "Cliente",
    ///   "dataCriacao": "2025-01-15T10:30:00Z",
    ///   "dataUltimaAtualizacao": "2025-01-20T14:45:00Z"
    /// }
    /// </example>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
    {
        var cliente = await _service.ObterPorIdAsync(id);
        if (cliente == null)
            return NotFound();

        return Ok(cliente);  // ClienteResponse com todos os dados
    }
}
```

### Mapping de Entidade para ClienteLista

```csharp
// Em ClienteService.cs
public async Task<IEnumerable<ClienteLista>> ListarTodosAsync()
{
    var clientes = await _repository.GetAllAsync();
    
    return clientes.Select(c => new ClienteLista
    {
        Id = c.ClienteId,
        Email = c.Email.Valor,
        Cpf = c.Cpf.FormatarComMascara(),  // "123.456.789-00"
        Role = c.Role.ToString()           // "Cliente"
    }).ToList();
}
```

### Exemplo de Resposta JSON

```json
[
  {
    "id": "12345678-1234-1234-1234-123456789012",
    "email": "joao@example.com",
    "cpf": "123.456.789-00",
    "role": "Cliente"
  },
  {
    "id": "87654321-4321-4321-4321-210987654321",
    "email": "maria@example.com",
    "cpf": "987.654.321-00",
    "role": "Gerente"
  },
  {
    "id": "11111111-2222-3333-4444-555555555555",
    "email": "admin@example.com",
    "cpf": "111.111.111-00",
    "role": "Admin"
  }
]
```

---

## 📝 Arquivo Completo

### ClienteLista.cs

```csharp
using System;

namespace NexusEcommerce.Application.DTOs
{
    /// <summary>
    /// Data Transfer Object (DTO) para listagem simplificada de clientes.
    /// 
    /// Usada em operações de listagem em massa (GET /api/clientes).
    /// Versão reduzida de ClienteResponse sem timestamps.
    /// 
    /// Mapeamento da entidade Cliente:
    /// - ClienteId → Id
    /// - Email.Valor → Email
    /// - Cpf (formatado) → Cpf
    /// - Role → Role (em string)
    /// 
    /// Benefícios:
    /// - Payload menor em listas grandes
    /// - Reduz consumo de banda
    /// - Mantém dados essenciais para identificação
    /// </summary>
    public class ClienteLista
    {
        /// <summary>
        /// Identificador único do cliente (GUID)
        /// </summary>
        /// <example>12345678-1234-1234-1234-123456789012</example>
        public Guid Id { get; set; }

        /// <summary>
        /// Endereço de email do cliente
        /// Vem do Value Object Email.Valor
        /// </summary>
        /// <example>joao@example.com</example>
        public string Email { get; set; }

        /// <summary>
        /// CPF do cliente formatado com máscara (XXX.XXX.XXX-XX)
        /// Vem do Value Object Cpf, formatado pelo service
        /// </summary>
        /// <example>123.456.789-00</example>
        public string Cpf { get; set; }

        /// <summary>
        /// Papel/Role do cliente no sistema
        /// Valores possíveis: "Cliente", "Gerente", "Admin"
        /// Convertido de enum Role para string
        /// </summary>
        /// <example>Cliente</example>
        public string Role { get; set; }
    }
}
```

---

## 💡 Por que?

1. **Otimização de Banda**: Lista sem timestamps = payload menor
2. **Separação de Responsabilidades**: Diferentes DTOs para diferentes casos de uso
3. **Flexibilidade**: Permite diferentes versões sem quebrar clientes consumidores
4. **Clareza de Intenção**: Nome `ClienteLista` deixa claro seu uso específico
5. **Performance**: Menos dados trafegando em operações de listagem

---

## 🔗 Relacionamentos de DTOs

```text
ClienteResponse
├─ Usado em: GET /api/clientes/{id} (detalhe)
├─ Usado em: POST /api/clientes (criação)
└─ Propriedades: Id, Email, Cpf, Role, DataCriacao, DataUltimaAtualizacao

ClienteLista (NOVO - ESTE PASSO)
├─ Usado em: GET /api/clientes (listagem)
├─ Usado em: GET /api/clientes?role=X (com filtros)
└─ Propriedades: Id, Email, Cpf, Role

RegistrarClienteRequest (PRÓXIMO PASSO)
├─ Usado em: POST /api/clientes (entrada)
└─ Propriedades: Email, Cpf, Role (opcional)

AtualizarClienteRequest (PRÓXIMO PASSO)
├─ Usado em: PUT /api/clientes/{id} (entrada)
└─ Propriedades: Email, Role (ambas opcionais)
```

---

## 📋 Checklist de Implementação

- ✅ Classe `ClienteLista` criada em `Application/DTOs/`
- ✅ 4 propriedades: Id, Email, Cpf, Role
- ✅ Todos os tipos corretos (Guid, string)
- ✅ XML documentation completo
- ✅ Exemplos de valores em comments
- ✅ Sem lógica de negócio (apenas container)
- ✅ Pode ser serializado para JSON automaticamente

---

## 🔗 Próximos Passos

### ➡️ PASSO 16: RegistrarClienteRequest

Criaremos o DTO para **receber dados** de criação de cliente via POST, com validações e propriedades opcionais.

### ➡️ PASSO 17: AtualizarClienteRequest

Criaremos o DTO para **receber dados** de atualização de cliente via PUT, com todas propriedades opcionais.

### ➡️ PASSO 18: Endpoints GET - Começaremos a implementar os controladores

Usaremos `ClienteLista` e `ClienteResponse` para retornar dados.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 15 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 3 (DTOs): 2/4 arquivos ✅ (ClienteResponse + ClienteLista)
