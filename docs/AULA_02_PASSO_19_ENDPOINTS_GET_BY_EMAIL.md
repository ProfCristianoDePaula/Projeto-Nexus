# 🎯 PASSO 19: Endpoints GET - Buscar por Email

## 🎯 Objetivo

Adicionar o endpoint **GET /api/clientes/email/{email}** para buscar um cliente específico por email. Este passo expande o controlador implementado no PASSO 18.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Api/
    └── Controllers/
        └── ClientesController.cs         ← MODIFICAR (adicionar GetByEmail)
```

---

## 📚 Conceito

### Por que Buscar por Email?

```text
Cenários de uso comum:

1. App Mobile
   - Usuário faz login com email + senha
   - App precisa buscar dados do cliente após autenticação
   - Mais natural usar email (que o usuário digita) do que ID

2. Dashboard Admin
   - Buscar cliente por email para editar/visualizar
   - Campo email é mais intuitivo que GUID

3. Integração com Terceiros
   - Email é identificador único e estável
   - Mais fácil que gerenciar GUIDs externamente

4. Relatórios e Auditoria
   - Buscar histórico por email do cliente
   - Email é referência compreensível
```

### Diferenças: GET /id vs GET /email

| Aspecto | /api/clientes/{id} | /api/clientes/email/{email} |
|--------|-------------------|----------------------------|
| **Identificador** | GUID (UUID) | String (email) |
| **Routing Conflict** | Nenhum | Potencial com wildcards |
| **Encoding URL** | Direto | Precisa URL encode (@, .) |
| **Performance** | Índice PK | Índice UNIQUE |
| **Caso de Uso** | Sistemas internos | Busca por usuário |

### URL Encoding para Email

```text
Email original: joao@example.com
URL encoded: joao%40example.com

Email original: maria.silva@corp.com.br
URL encoded: maria.silva%40corp.com.br

CURL automático faz encoding:
curl -X GET "http://localhost:5000/api/clientes/email/joao@example.com"
```

---

## 🔍 Detalhes

### Routing com Email

```csharp
// ⚠️ CUIDADO: Potencial conflito de rotas
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    // ✅ MAIS ESPECÍFICA - Vem primeira
    [HttpGet("email/{email}")]
    public async Task<ActionResult<ClienteResponse>> GetByEmail(string email)
    {
        // ...
    }

    // ✅ MENOS ESPECÍFICA - Vem depois (GUID é mais restritivo)
    [HttpGet("{id}")]
    public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
    {
        // ...
    }
}

// Fluxo de decisão do routing:
GET /api/clientes/joao@example.com
  → Tenta rotas em ordem
  → "email/{email}" combina!
  → Vai para GetByEmail

GET /api/clientes/12345678-1234-1234-1234-123456789012
  → Tenta rotas em ordem
  → "email/{email}" combina (email poderia ser um GUID string)
  → MAS vem {id} também
  → Model Binding tenta Guid.Parse()
  → ✅ Sucesso se for GUID válido
```

### Validações para Email

```csharp
public async Task<ActionResult<ClienteResponse>> GetByEmail(string email)
{
    // ✅ Validar entrada
    if (string.IsNullOrWhiteSpace(email))
        return BadRequest("Email não pode ser vazio");

    if (!email.Contains("@"))
        return BadRequest("Email inválido (falta @)");

    if (email.Length > 255)
        return BadRequest("Email muito longo");

    // ✅ Buscar
    var cliente = await _service.GetByEmailAsync(email);

    // ✅ Retornar resultado
    if (cliente == null)
        return NotFound("Cliente não encontrado");

    return Ok(cliente);
}
```

### Performance: Índice no BD

```sql
-- Índice UNIQUE no email (já configurado no PASSO 08)
CREATE UNIQUE INDEX IX_Cliente_Email 
  ON Clientes(Email_Valor)
  WHERE Ativo = 1;  -- Query filter aplicado
```

---

## ✅ Resultado Esperado

### Exemplos de Requisição

#### ✅ Válida - Email Correto

```bash
curl -X GET "http://localhost:5000/api/clientes/email/joao@example.com" \
  -H "Accept: application/json"
```

Response 200:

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

#### ✅ Válida - Email URL Encoded

```bash
# Ambas funcionam (curl faz encoding automático)
curl -X GET "http://localhost:5000/api/clientes/email/maria.silva@corp.com.br"
curl -X GET "http://localhost:5000/api/clientes/email/maria.silva%40corp.com.br"
```

#### ❌ Erro - Email Vazio

```bash
curl -X GET "http://localhost:5000/api/clientes/email/" \
  -H "Accept: application/json"
```

Response 400:

```json
{
  "mensagem": "Email não pode ser vazio"
}
```

#### ❌ Erro - Email Inválido

```bash
curl -X GET "http://localhost:5000/api/clientes/email/email_sem_arroba" \
  -H "Accept: application/json"
```

Response 400:

```json
{
  "mensagem": "Email inválido (falta @)"
}
```

#### ❌ Erro - Não Encontrado

```bash
curl -X GET "http://localhost:5000/api/clientes/email/ninguem@example.com" \
  -H "Accept: application/json"
```

Response 404:

```json
{
  "mensagem": "Cliente não encontrado"
}
```

---

## 📝 Modificação do Controlador

### ClientesController.cs (Adicionar Método)

Adicione este método à classe `ClientesController` do PASSO 18:

```csharp
/// <summary>
/// Obtém um cliente por email
/// </summary>
/// <param name="email">Email único do cliente</param>
/// <returns>Dados completos do cliente</returns>
/// <remarks>
/// Exemplo de requisição:
/// 
///     GET /api/clientes/email/joao@example.com
/// 
/// Validações:
/// - Email não pode ser vazio
/// - Email deve conter @
/// - Email pode ter no máximo 255 caracteres
/// - Cliente deve existir e estar ativo (soft delete)
/// 
/// Nota: Email é case-insensitive no banco de dados
/// </remarks>
/// <response code="200">Cliente encontrado com sucesso</response>
/// <response code="400">Email inválido ou vazio</response>
/// <response code="404">Cliente com esse email não encontrado</response>
/// <example>
/// GET /api/clientes/email/joao@example.com
/// 
/// Response 200 OK:
/// {
///   "id": "12345678-1234-1234-1234-123456789012",
///   "email": "joao@example.com",
///   "cpf": "123.456.789-00",
///   "role": "Cliente",
///   "dataCriacao": "2025-01-15T10:30:00Z",
///   "dataUltimaAtualizacao": "2025-01-15T10:30:00Z"
/// }
/// </example>
[HttpGet("email/{email}")]
[ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<ActionResult<ClienteResponse>> GetByEmail(string email)
{
    // ✅ Validar entrada
    if (string.IsNullOrWhiteSpace(email))
        return BadRequest(new { mensagem = "Email não pode ser vazio" });

    if (!email.Contains("@"))
        return BadRequest(new { mensagem = "Email inválido (falta @)" });

    if (email.Length > 255)
        return BadRequest(new { mensagem = "Email muito longo (máx 255 caracteres)" });

    try
    {
        // ✅ Chamar serviço
        var cliente = await _service.GetByEmailAsync(email);

        // ✅ Verificar se encontrou
        if (cliente == null)
            return NotFound(new { mensagem = "Cliente não encontrado" });

        // ✅ Retornar sucesso
        return Ok(cliente);
    }
    catch (Exception ex)
    {
        // ❌ Erro interno
        return StatusCode(StatusCodes.Status500InternalServerError,
            new { mensagem = "Erro ao buscar cliente", erro = ex.Message });
    }
}
```

---

## 🔗 Ordem de Métodos no Controlador

```csharp
[ApiController]
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    private readonly IClienteService _service;

    public ClientesController(IClienteService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    // ====================================================================
    // GET ENDPOINTS
    // ====================================================================

    // 1️⃣ MAIS ESPECÍFICA - email/{email}
    [HttpGet("email/{email}")]
    public async Task<ActionResult<ClienteResponse>> GetByEmail(string email)
    {
        // ... implementação acima ...
    }

    // 2️⃣ MENOS ESPECÍFICA - {id}
    [HttpGet("{id}")]
    public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
    {
        // ... do PASSO 18 ...
    }

    // 3️⃣ SEM PARÂMETRO - listar todos (próximo passo)
    // [HttpGet]
    // public async Task<ActionResult<IEnumerable<ClienteLista>>> GetAll()
    // {
    //     // ... será adicionado no PASSO 20 ...
    // }
}
```

**⚠️ IMPORTANTE**: Rotas mais específicas **devem vir ANTES** de rotas menos específicas!

---

## 💡 Por que?

1. **Flexibilidade**: Permite buscar cliente de múltiplas formas
2. **Usabilidade**: Email é mais intuitivo que GUID para usuários
3. **Segurança**: Email validado antes de consultar BD
4. **Performance**: Índice UNIQUE no email garante busca rápida
5. **Separação**: Diferentes endpoints para diferentes casos de uso

---

## 📋 Checklist de Implementação

- ✅ Método `GetByEmail(string email)` adicionado
- ✅ Route: `[HttpGet("email/{email}")]`
- ✅ Validação: email não vazio
- ✅ Validação: email contém @
- ✅ Validação: email não > 255 caracteres
- ✅ Responses corretos: 200, 400, 404
- ✅ ProducesResponseType documentado
- ✅ XML documentation completa
- ✅ Try-catch com tratamento de erro 500
- ✅ **Localização**: email/{email} ANTES de {id} para evitar conflito de rotas

---

## 🧪 Teste Prático

### Via cURL

```bash
# 1. Testar email válido (sucesso 200)
curl -X GET "http://localhost:5000/api/clientes/email/joao@example.com"

# 2. Testar email não existente (404)
curl -X GET "http://localhost:5000/api/clientes/email/ninguem@example.com"

# 3. Testar email inválido (400)
curl -X GET "http://localhost:5000/api/clientes/email/sem-arroba"

# 4. Testar email URL encoded
curl -X GET "http://localhost:5000/api/clientes/email/maria.silva%40corp.com.br"
```

### Via Scalar/Swagger

1. Acessar <http://localhost:5000/scalar>
2. Procurar `GET /api/clientes/email/{email}`
3. Clicar "Try it out"
4. Informar email (ex: joao@example.com)
5. Observar resposta

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}      (ESTE PASSO)
⏳ PASSO 20: GET /api/clientes
⏳ PASSO 21: GET /api/clientes?role={role}
⏳ PASSO 22: Validações e Tratamento
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 20: GET /api/clientes - Listar Todos

Adicionar endpoint para retornar lista de `ClienteLista` com paginação.

### ➡️ PASSO 21: Query Parameters para Filtros

Adicionar filtros: `?role=Cliente`, `?email=joao`, etc.

### ➡️ PASSO 22: Validações Centralizadas

Criar exception handlers globais e middleware de erro.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 19 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 4 (Endpoints): 2/5 arquivos ✅ (GetById + GetByEmail)
