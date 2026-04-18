# 🎯 PASSO 17: Data Transfer Object - AtualizarClienteRequest

## 🎯 Objetivo

Criar o DTO `AtualizarClienteRequest` - um objeto que recebe dados para atualizar um cliente existente via PUT. Diferente de RegistrarClienteRequest, todos os campos são **opcionais**, permitindo atualizações parciais.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Application/
    └── DTOs/
        └── AtualizarClienteRequest.cs   ← CRIAR (DTO de entrada para atualização)
```

---

## 📚 Conceito

### O que é AtualizarClienteRequest?

`AtualizarClienteRequest` é um DTO **de entrada** (request) para atualizar um cliente existente:

```text
┌────────────────────────────────────────────────┐
│  PUT /api/clientes/{id}                        │
├────────────────────────────────────────────────┤
│  {                                             │
│    "email": "novo_email@example.com",          │
│    "role": "Gerente"                           │
│  }                                             │
│  ↓ Mapeado para AtualizarClienteRequest        │
│  ↓ Validado                                    │
│  ↓ Processado pelo Service                     │
│  ↓ Apenas campos informados são atualizados    │
│  ↓ Retorna ClienteResponse                     │
├────────────────────────────────────────────────┤
│  Response 200 OK                               │
│  {                                             │
│    "id": "...",                                │
│    "email": "novo_email@example.com",          │
│    "cpf": "123.456.789-00",       (inalterado) │
│    "role": "Gerente",             (atualizado) │
│    "dataCriacao": "2025-01-21...",             │
│    "dataUltimaAtualizacao": "2025-01-21..."    │
│  }                                             │
└────────────────────────────────────────────────┘
```

### Diferenças: Request vs Update DTO

| Aspecto | RegistrarClienteRequest | AtualizarClienteRequest |
|--------|----------------------|----------------------|
| **Uso** | POST /api/clientes | PUT /api/clientes/{id} |
| **Email** | ✅ Obrigatório | ❌ Opcional |
| **Cpf** | ✅ Obrigatório | ❌ NÃO pode atualizar |
| **Role** | ❌ Opcional | ❌ Opcional |
| **Caso de Uso** | Criar novo | Atualizar existente |
| **Atualização Parcial** | N/A | ✅ Sim (apenas campos fornecidos) |

### Por que Role é obrigatório em Registro mas opcional em Atualização?

```text
Registro (POST):
┌──────────────────────────────────────────────┐
│ Novo cliente sempre precisa de um role       │
│ Se não informar, usa padrão "Cliente"        │
│ (sempre tem um valor inicial)                │
└──────────────────────────────────────────────┘

Atualização (PUT):
┌──────────────────────────────────────────────┐
│ Cliente já existe e já tem um role           │
│ Se não informar role, mantém o atual         │
│ (atualização parcial)                        │
└──────────────────────────────────────────────┘
```

---

## 🔍 Detalhes

### Campos e Regras

```csharp
public class AtualizarClienteRequest
{
    // ❌ OPCIONAL - se informado, atualiza; se nulo, mantém atual
    public string Email { get; set; }

    // ❌ NÃO PERMITIDO - CPF não pode ser alterado após criação
    // (por isso não existe neste DTO)

    // ❌ OPCIONAL - se informado, atualiza; se nulo, mantém atual
    public string Role { get; set; }
}
```

### Lógica de Atualização

```csharp
public async Task<ClienteResponse> AtualizarAsync(Guid id, AtualizarClienteRequest request)
{
    var cliente = await _repository.GetByIdAsync(id);
    if (cliente == null)
        throw new KeyNotFoundException($"Cliente {id} não encontrado");

    // ✅ Se Email foi informado (não é nulo/vazio)
    if (!string.IsNullOrEmpty(request.Email))
    {
        // Validar duplicata
        if (request.Email != cliente.Email.Valor && 
            await _repository.ExistsByEmailAsync(request.Email))
            throw new InvalidOperationException("Email já registrado");

        // Atualizar apenas se diferente
        cliente.AtualizarEmail(Email.Criar(request.Email));
    }

    // ✅ Se Role foi informado (não é nulo/vazio)
    if (!string.IsNullOrEmpty(request.Role))
    {
        // Validar enum
        if (Enum.TryParse<Role>(request.Role, out var role))
            cliente.AtualizarRole(role);
        else
            throw new InvalidOperationException("Role inválido");
    }

    await _repository.UpdateAsync(cliente);
    return MapToResponse(cliente);
}
```

### Cenários de Uso

#### Cenário 1: Atualizar apenas Email

```json
PUT /api/clientes/12345678-1234-1234-1234-123456789012
{
  "email": "novo_email@example.com"
}
```

✅ Email é atualizado, role mantém valor anterior

#### Cenário 2: Atualizar apenas Role

```json
PUT /api/clientes/12345678-1234-1234-1234-123456789012
{
  "role": "Gerente"
}
```

✅ Role é atualizado, email mantém valor anterior

#### Cenário 3: Atualizar ambos

```json
PUT /api/clientes/12345678-1234-1234-1234-123456789012
{
  "email": "novo_email@example.com",
  "role": "Admin"
}
```

✅ Ambos são atualizados

#### Cenário 4: Enviar vazio (tudo mantém)

```json
PUT /api/clientes/12345678-1234-1234-1234-123456789012
{}
```

✅ Nenhuma alteração (operação válida mas "noop")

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
    /// Atualiza um cliente existente (atualização parcial permitida)
    /// </summary>
    /// <param name="id">ID do cliente a atualizar</param>
    /// <param name="request">Dados a atualizar (todos opcionais)</param>
    /// <returns>
    /// 200 OK com dados atualizados do cliente
    /// 400 Bad Request se dados inválidos
    /// 404 Not Found se cliente não existe
    /// 409 Conflict se email já existe em outro cliente
    /// </returns>
    /// <example>
    /// PUT /api/clientes/12345678-1234-1234-1234-123456789012
    /// Content-Type: application/json
    /// 
    /// {
    ///   "email": "novo_email@example.com",
    ///   "role": "Gerente"
    /// }
    /// 
    /// Response 200:
    /// {
    ///   "id": "12345678-1234-1234-1234-123456789012",
    ///   "email": "novo_email@example.com",
    ///   "cpf": "123.456.789-00",
    ///   "role": "Gerente",
    ///   "dataCriacao": "2025-01-15T10:30:00Z",
    ///   "dataUltimaAtualizacao": "2025-01-21T15:45:00Z"
    /// }
    /// </example>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClienteResponse>> Atualizar(
        Guid id, 
        AtualizarClienteRequest request)
    {
        // ✅ Validar ID
        if (id == Guid.Empty)
            return BadRequest("ID inválido");

        // ✅ Validar se algo foi informado (não obrigatório, mas prudente)
        if (string.IsNullOrEmpty(request?.Email) && string.IsNullOrEmpty(request?.Role))
            return BadRequest("Informe pelo menos um campo para atualizar");

        try
        {
            var cliente = await _service.AtualizarAsync(id, request);
            return Ok(cliente);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { mensagem = "Cliente não encontrado" });
        }
        catch (InvalidOperationException ex)
        {
            // Email duplicado ou Role inválido
            if (ex.Message.Contains("Email"))
                return Conflict(new { mensagem = ex.Message });
            
            return BadRequest(new { mensagem = ex.Message });
        }
    }
}
```

### Exemplos de Resposta

#### ✅ Sucesso - Ambos Atualizados

```text
PUT /api/clientes/12345678-1234-1234-1234-123456789012

Request:
{
  "email": "novo@example.com",
  "role": "Gerente"
}

Response 200:
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "novo@example.com",
  "cpf": "123.456.789-00",
  "role": "Gerente",
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T15:45:00Z"
}
```

#### ✅ Sucesso - Apenas Email Atualizado

```text
PUT /api/clientes/12345678-1234-1234-1234-123456789012

Request:
{
  "email": "outro@example.com"
}

Response 200:
{
  "id": "12345678-1234-1234-1234-123456789012",
  "email": "outro@example.com",
  "cpf": "123.456.789-00",
  "role": "Cliente",        ← Mantém valor anterior
  "dataCriacao": "2025-01-15T10:30:00Z",
  "dataUltimaAtualizacao": "2025-01-21T15:47:00Z"
}
```

#### ❌ Erro - Cliente não existe

```text
PUT /api/clientes/99999999-9999-9999-9999-999999999999

Response 404:
{
  "mensagem": "Cliente não encontrado"
}
```

#### ❌ Erro - Email já existe

```text
PUT /api/clientes/12345678-1234-1234-1234-123456789012

Request:
{
  "email": "joao@example.com"  ← Email já pertence a outro cliente
}

Response 409:
{
  "mensagem": "Email já registrado"
}
```

---

## 📝 Arquivo Completo

### AtualizarClienteRequest.cs

```csharp
using System.ComponentModel.DataAnnotations;

namespace NexusEcommerce.Application.DTOs
{
    /// <summary>
    /// Data Transfer Object (DTO) para requisição de atualização de cliente.
    /// 
    /// Recebido via PUT /api/clientes/{id}
    /// Todos os campos são OPCIONAIS (atualização parcial permitida)
    /// 
    /// Campos que podem ser atualizados:
    /// - Email: opcional, se informado, atualiza
    /// - Role: opcional, se informado, atualiza
    /// 
    /// Campos que NÃO podem ser atualizados:
    /// - Cpf: imutável (não faz parte deste DTO)
    /// - Id: imutável (identificador)
    /// - DataCriacao: imutável (auditoria)
    /// 
    /// Mapeamento:
    /// - Email → Cliente.Email (Value Object)
    /// - Role → Cliente.Role (Enum)
    /// 
    /// Validações:
    /// - Email: formato válido se informado, máx 255 caracteres
    /// - Role: enum válido se informado
    /// 
    /// Nota: Diferente de RegistrarClienteRequest onde Email/Cpf são obrigatórios,
    /// aqui todos campos são opcionais para permitir atualizações parciais.
    /// </summary>
    public class AtualizarClienteRequest
    {
        /// <summary>
        /// Novo endereço de email (OPCIONAL)
        /// Se não informado ou nulo, email atual não é alterado
        /// Se informado, deve ser email válido e não existir em outro cliente
        /// </summary>
        /// <example>novo_email@example.com</example>
        [EmailAddress(ErrorMessage = "Email inválido")]
        [StringLength(255, MinimumLength = 5, ErrorMessage = "Email deve ter entre 5 e 255 caracteres")]
        public string Email { get; set; }

        /// <summary>
        /// Novo papel/role do cliente no sistema (OPCIONAL)
        /// Se não informado ou nulo, role atual não é alterado
        /// Valores possíveis: "Cliente", "Gerente", "Admin"
        /// </summary>
        /// <example>Gerente</example>
        [StringLength(50, MinimumLength = 1, ErrorMessage = "Role deve ter entre 1 e 50 caracteres")]
        public string Role { get; set; }

        // ❌ Cpf NÃO está aqui porque NÃO pode ser alterado após criação
        // ❌ Id NÃO está aqui porque vem pela rota (PUT /api/clientes/{id})
    }
}
```

---

## 💡 Por que?

1. **Atualização Parcial**: Campos opcionais permitem atualizar apenas o que é necessário
2. **Imutabilidade Inteligente**: Cpf não pode ser alterado (regra de negócio)
3. **Segurança**: Explícita quais campos podem ser modificados
4. **Flexibilidade**: Clientes podem fazer requisições simples ou complexas
5. **Validação**: Email e Role validados mesmo quando opcionais
6. **Separação**: DTO diferente para criar vs atualizar

---

## 📋 Checklist de Implementação

- ✅ Classe `AtualizarClienteRequest` criada em `Application/DTOs/`
- ✅ Propriedade Email: [EmailAddress], [StringLength], OPCIONAL
- ✅ Propriedade Role: [StringLength], OPCIONAL
- ✅ SEM propriedade Cpf (imutável)
- ✅ SEM propriedade Id (vem pela rota)
- ✅ XML documentation completo com exemplos
- ✅ Comentários explicando por que certos campos não estão presentes
- ✅ Sem lógica de negócio (apenas container)
- ✅ Pronto para Model Binding do ASP.NET Core

---

## 🔗 Relacionamentos entre DTOs

```text
Criação de Cliente:
  RegistrarClienteRequest (input)
    ↓ (valida + mapeia)
  Cliente (entidade)
    ↓ (persiste)
  ClienteResponse (output)

Atualização de Cliente:
  AtualizarClienteRequest (input)
    ↓ (valida + mapeia parcial)
  Cliente (entidade - apenas campos fornecidos)
    ↓ (persiste)
  ClienteResponse (output)

Listagem de Clientes:
  Repository.GetAllAsync()
    ↓
  List<Cliente>
    ↓ (mapeia cada um)
  List<ClienteLista> (output)

Detalhe de Cliente:
  Repository.GetByIdAsync(id)
    ↓
  Cliente
    ↓ (mapeia completo)
  ClienteResponse (output)
```

---

## ✅ Verificação de Sucesso

- ✅ Classe `AtualizarClienteRequest` criada em `Application/DTOs/`
- ✅ Propriedades: Email [optional, EmailAddress], Role [optional, StringLength]
- ✅ SEM propriedade Cpf (regra de negócio: imutável)
- ✅ XML documentation explicando por que certos campos não estão
- ✅ Validações Data Annotations apropriadas
- ✅ Sem lógica de negócio
- ✅ Pronto para Model Binding e atualização parcial

---

## 🎯 BLOCO 3 - COMPLETO! ✅

```text
PASSO 14: ClienteResponse      ✅ (DTO para respostas de detalhe)
PASSO 15: ClienteLista         ✅ (DTO para respostas de listagem)
PASSO 16: RegistrarClienteRequest  ✅ (DTO para criar cliente)
PASSO 17: AtualizarClienteRequest  ✅ (DTO para atualizar cliente)
```

---

## 🔗 Próximos Passos

### ➡️ BLOCO 4: Endpoints GET (PASSOS 18-22)

Usaremos os DTOs criados para implementar:

- PASSO 18: GET /api/clientes/{id} (retorna ClienteResponse)
- PASSO 19: GET /api/clientes by email (retorna ClienteResponse)
- PASSO 20: GET /api/clientes (retorna List<ClienteLista>)
- PASSO 21: GET /api/clientes?role=X (retorna List<ClienteLista> filtrada)
- PASSO 22: Validações e tratamento de erros

### ➡️ BLOCO 5: Endpoints Avançados (PASSOS 23-27)

- PASSO 23: POST /api/clientes (recebe RegistrarClienteRequest)
- PASSO 24: PUT /api/clientes/{id} (recebe AtualizarClienteRequest)
- PASSO 25: DELETE /api/clientes/{id}
- PASSO 26: Endpoints de Endereco
- PASSO 27: Tratamento global de exceções

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 17 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 3 (DTOs): 4/4 arquivos ✅ **COMPLETO!**

- ClienteResponse
- ClienteLista  
- RegistrarClienteRequest
- AtualizarClienteRequest

**Próximo: BLOCO 4 - ENDPOINTS GET (PASSOS 18-22)**
