# 🎯 PASSO 16: Data Transfer Object - RegistrarClienteRequest

## 🎯 Objetivo

Criar o DTO `RegistrarClienteRequest` - um objeto que recebe os dados necessários para criar um novo cliente via POST. Este DTO valida entrada de dados, garante obrigatoriedade de campos e tipagem correta.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Application/
    └── DTOs/
        └── RegistrarClienteRequest.cs   ← CRIAR (DTO de entrada)
```

---

## 📚 Conceito

### O que é RegistrarClienteRequest?

`RegistrarClienteRequest` é um DTO **de entrada** (request) que encapsula os dados necessários para criar um novo cliente:

```text
┌────────────────────────────────────────────┐
│  POST /api/clientes                        │
├────────────────────────────────────────────┤
│  {                                         │
│    "email": "novo@example.com",            │
│    "cpf": "111.222.333-44",                │
│    "role": "Cliente" (opcional)            │
│  }                                         │
│  ↓ Mapeado para RegistrarClienteRequest    │
│  ↓ Validado                                │
│  ↓ Processado pelo Service                 │
│  ↓ Entidade Cliente criada                 │
│  ↓ Retorna ClienteResponse                 │
├────────────────────────────────────────────┤
│  Response 201 Created                      │
│  {                                         │
│    "id": "...",                            │
│    "email": "novo@example.com",            │
│    "cpf": "111.222.333-44",                │
│    "role": "Cliente",                      │
│    "dataCriacao": "2025-01-21...",         │
│    "dataUltimaAtualizacao": "2025-01-21..."│
│  }                                         │
└────────────────────────────────────────────┘
```

### Ciclo de Vida

```text
1. Cliente HTTP envia POST /api/clientes
2. ASP.NET Core deserializa JSON → RegistrarClienteRequest
3. Model Binding aplica validações (Data Annotations)
4. Se válido → Controller processa
5. Se inválido → Retorna 400 Bad Request com erros
6. Service mapeia RegistrarClienteRequest → Cliente (entidade)
7. Repository persiste Cliente no BD
8. Service mapeia Cliente → ClienteResponse
9. Retorna 201 Created com ClienteResponse
```

### Fluxo de Dados

```text
JSON Input
    ↓
RegistrarClienteRequest (DTO)
    ↓
[Validação: Email, Cpf obrigatórios]
    ↓
ClienteService
    ↓
Cliente entity (domínio)
    ↓
BD
    ↓
ClienteResponse (DTO saída)
    ↓
JSON Response
```

---

## 🔍 Detalhes

### Campos Obrigatórios vs Opcionais

| Campo | Tipo | Obrigatório | Descrição |
|-------|------|------------|-----------|
| **Email** | string | ✅ Sim | Email único, válido |
| **Cpf** | string | ✅ Sim | CPF válido com ou sem máscara |
| **Role** | string | ❌ Não | Padrão: "Cliente", pode ser "Gerente", "Admin" |

### Validações Necessárias

```csharp
public class RegistrarClienteRequest
{
    // ✅ OBRIGATÓRIO, não nulo nem vazio, máx 255 caracteres
    public string Email { get; set; }

    // ✅ OBRIGATÓRIO, não nulo nem vazio
    public string Cpf { get; set; }

    // ❌ OPCIONAL, padrão é "Cliente"
    public string Role { get; set; } = "Cliente";
}
```

### Validações no Service

```csharp
public async Task<ClienteResponse> RegistrarAsync(RegistrarClienteRequest request)
{
    // ✅ Validação duplicata
    if (await _repository.ExistsByEmailAsync(request.Email))
        throw new InvalidOperationException("Email já registrado");

    if (await _repository.ExistsByCpfAsync(request.Cpf))
        throw new InvalidOperationException("CPF já registrado");

    // ✅ Validação de domínio (Value Objects)
    var email = Email.Criar(request.Email);  // Pode lançar exceção
    var cpf = Cpf.Criar(request.Cpf);        // Pode lançar exceção

    // ... criar cliente, etc
}
```

---

## ✅ Resultado Esperado

### Uso no Controlador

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
    /// Registra um novo cliente
    /// </summary>
    /// <param name="request">Dados do cliente a registrar</param>
    /// <returns>
    /// 201 Created com dados do cliente criado
    /// 400 Bad Request se dados inválidos
    /// 409 Conflict se email/CPF já existem
    /// </returns>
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
    /// Response 201:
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
    public async Task<ActionResult<ClienteResponse>> Registrar(RegistrarClienteRequest request)
    {
        // ✅ ModelState valida automaticamente
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var cliente = await _service.RegistrarAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = cliente.Id }, cliente);
        }
        catch (InvalidOperationException ex)
        {
            // Email/CPF já existe
            return Conflict(new { mensagem = ex.Message });
        }
    }

    private IActionResult GetById(Guid id)
    {
        // Referência para CreatedAtAction
        return Ok();
    }
}
```

### Exemplos de Requisição

#### ✅ Válida - Mínima (Role padrão)

```json
{
  "email": "joao@example.com",
  "cpf": "123.456.789-00"
}
```

→ Role assume padrão "Cliente"

#### ✅ Válida - Completa

```json
{
  "email": "maria@example.com",
  "cpf": "987.654.321-00",
  "role": "Gerente"
}
```

#### ❌ Inválida - Email faltando

```json
{
  "cpf": "123.456.789-00",
  "role": "Cliente"
}
```

→ Erro 400: Email is required

#### ❌ Inválida - CPF faltando

```json
{
  "email": "teste@example.com",
  "role": "Cliente"
}
```

→ Erro 400: Cpf is required

#### ❌ Inválida - Email duplicado

```json
{
  "email": "joao@example.com",  // Já existe!
  "cpf": "111.222.333-44"
}
```

→ Erro 409 Conflict: Email já registrado

---

## 📝 Arquivo Completo

### RegistrarClienteRequest.cs

```csharp
using System.ComponentModel.DataAnnotations;

namespace NexusEcommerce.Application.DTOs
{
    /// <summary>
    /// Data Transfer Object (DTO) para requisição de registro/criação de cliente.
    /// 
    /// Recebido via POST /api/clientes
    /// Valida entrada de dados antes do processamento
    /// 
    /// Mapeamento para entidade Cliente:
    /// - Email → Email.Criar(email)
    /// - Cpf → Cpf.Criar(cpf)
    /// - Role → Enum Role
    /// 
    /// Validações:
    /// - Email: obrigatório, formato válido, máx 255 caracteres
    /// - Cpf: obrigatório, com ou sem máscara
    /// - Role: opcional, padrão "Cliente"
    /// 
    /// Model Binding aplica [Required], [EmailAddress], etc automaticamente.
    /// Validações de negócio (duplicata, domínio) são feitas no Service.
    /// </summary>
    public class RegistrarClienteRequest
    {
        /// <summary>
        /// Endereço de email do cliente (obrigatório)
        /// Deve ser um email válido
        /// Será convertido para Value Object Email.Criar(email)
        /// Verificação de duplicata é feita no Service
        /// </summary>
        /// <example>joao@example.com</example>
        [Required(ErrorMessage = "Email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [StringLength(255, MinimumLength = 5, ErrorMessage = "Email deve ter entre 5 e 255 caracteres")]
        public string Email { get; set; }

        /// <summary>
        /// CPF do cliente (obrigatório)
        /// Aceita com ou sem máscara (123.456.789-00 ou 12345678900)
        /// Será convertido para Value Object Cpf.Criar(cpf)
        /// Validação de CPF válido e duplicata é feita no Service
        /// </summary>
        /// <example>123.456.789-00</example>
        [Required(ErrorMessage = "CPF é obrigatório")]
        [StringLength(14, MinimumLength = 11, ErrorMessage = "CPF inválido")]
        public string Cpf { get; set; }

        /// <summary>
        /// Papel/Role do cliente no sistema (opcional)
        /// Valores possíveis: "Cliente", "Gerente", "Admin"
        /// Se não informado, padrão é "Cliente"
        /// Convertido de string para enum Role no Service
        /// </summary>
        /// <example>Cliente</example>
        [StringLength(50, MinimumLength = 1, ErrorMessage = "Role deve ter entre 1 e 50 caracteres")]
        public string Role { get; set; } = "Cliente";
    }
}
```

---

## 💡 Por que?

1. **Validação de Entrada**: Data Annotations validam antes de chegar ao service
2. **Separação**: Request DTO distinto de Response DTO (diferentes propósitos)
3. **Segurança**: Explícita quais campos são aceitos na criação
4. **Documentação**: Attributes ([Required], [EmailAddress]) documentam regras
5. **Tratamento de Erros**: ModelState automático retorna erros claros ao cliente
6. **Flexibilidade**: Role opcional permite diferentes fluxos de criação

---

## 📋 Validações Implementadas

### No DTO (Data Annotations)

- ✅ `[Required]` - Email obrigatório
- ✅ `[Required]` - Cpf obrigatório
- ✅ `[EmailAddress]` - Formato de email válido
- ✅ `[StringLength]` - Limites de caracteres

### No Service (Lógica de Negócio)

- ✅ Email já existe no BD? → Erro 409 Conflict
- ✅ CPF já existe no BD? → Erro 409 Conflict
- ✅ Email válido segundo Value Object? → Erro se inválido
- ✅ CPF válido segundo Value Object? → Erro se inválido
- ✅ Role é um enum válido? → Erro se inválido

---

## 🔗 Relacionamentos

```text
RegistrarClienteRequest (INPUT)
├─ POST /api/clientes
├─ Validado via Data Annotations
├─ Mapeado para Cliente (entidade)
└─ Retorna ClienteResponse (OUTPUT)
```

---

## 📌 Comparação: Diferentes DTOs

| DTO | Uso | Campos | Obrigatório |
|-----|-----|--------|------------|
| **RegistrarClienteRequest** | POST (entrada) | Email, Cpf, Role | Email ✅, Cpf ✅, Role ❌ |
| **AtualizarClienteRequest** | PUT (entrada) | Email, Role | Ambos ❌ |
| **ClienteLista** | GET (saída) | Id, Email, Cpf, Role | N/A |
| **ClienteResponse** | GET (saída) | Id, Email, Cpf, Role, Datas | N/A |

---

## ✅ Verificação de Sucesso

- ✅ Classe `RegistrarClienteRequest` criada em `Application/DTOs/`
- ✅ Propriedades: Email [Required], Cpf [Required], Role (padrão "Cliente")
- ✅ Validações Data Annotations aplicadas
- ✅ XML documentation completo com exemplos
- ✅ Sem lógica de negócio
- ✅ Pronto para Model Binding do ASP.NET Core

---

## 🔗 Próximos Passos

### ➡️ PASSO 17: AtualizarClienteRequest

Criaremos um DTO similar para **atualizar** cliente via PUT, com campos opcionais.

### ➡️ PASSO 18: Endpoints GET

Começaremos a implementar os controladores que usam estes DTOs.

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 16 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 3 (DTOs): 3/4 arquivos ✅ (ClienteResponse + ClienteLista + RegistrarClienteRequest)
