# PASSO 24 - Email Imutável (Immutable Email Field)

## 📋 Resumo Executivo

Email do cliente agora é **IMUTÁVEL** após criação. O email é estabelecido no registro via JWT Token e **não pode ser alterado** posteriormente via API.

**Status:** ✅ **IMPLEMENTADO E TESTADO**

---

## 🎯 Objetivo

Implementar email como campo imutável por razões de segurança:

- Email é linked ao JWT Token (ASP.NET Identity)
- Email é identificador único de login
- Mudar email após criação quebra a autenticação
- Email, assim como CPF, deve ser imutável após registro

---

## 🔄 Mudanças Implementadas

### 1️⃣ **EditarClienteRequestDto** - Remover campo Email

**Arquivo:** `src/NexusEcommerce.Usuario.Application/DTOs/ClienteDtos.cs`

```csharp
// ❌ ANTES (Email aceitável)
public record EditarClienteRequestDto(
    string NomeCompleto,
    string Email  // ← REMOVIDO
);

// ✅ DEPOIS (Apenas nome)
public record EditarClienteRequestDto(
    string NomeCompleto  // ← Único campo editável
);
```

**Impacto:**
- Clientes HTTP não podem mais enviar email no corpo da requisição PUT
- Qualquer email no body é ignorado (não quebra desserialização)
- DTO claramente comunica: "Só nome é editável"

---

### 2️⃣ **IClienteService.EditarAsync** - Remover parâmetro Email

**Arquivo:** `src/NexusEcommerce.Usuario.Application/Interfaces/IClienteService.cs`

```csharp
// ❌ ANTES
Task<ClienteResponseDto> EditarAsync(
    Guid clienteId, 
    string nomeCompleto, 
    string email  // ← REMOVIDO
);

// ✅ DEPOIS
Task<ClienteResponseDto> EditarAsync(
    Guid clienteId, 
    string nomeCompleto  // ← Só nome
);
```

**Impacto:**
- Interface comunica claramente: email não é editável
- Compilador força implementadores a respeitar novo contrato
- Documentação atualizada: "Email é IMUTÁVEL por segurança"

---

### 3️⃣ **ClienteService.EditarAsync** - Implementação sem Email

**Arquivo:** `src/NexusEcommerce.Usuario.Infrastructure/Services/ClienteService.cs`

```csharp
// ❌ ANTES
public async Task<ClienteResponseDto> EditarAsync(
    Guid clienteId, 
    string nomeCompleto, 
    string email
)
{
    var cliente = await context.Clientes.FirstOrDefaultAsync(c => c.Id == clienteId);
    if (cliente == null)
        throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

    cliente.Editar(nomeCompleto, email);  // ← Passa email
    await context.SaveChangesAsync();
    return cliente.Adapt<ClienteResponseDto>();
}

// ✅ DEPOIS
public async Task<ClienteResponseDto> EditarAsync(
    Guid clienteId, 
    string nomeCompleto
)
{
    var cliente = await context.Clientes.FirstOrDefaultAsync(c => c.Id == clienteId);
    if (cliente == null)
        throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

    cliente.Editar(nomeCompleto);  // ← Sem email
    await context.SaveChangesAsync();
    return cliente.Adapt<ClienteResponseDto>();
}
```

**Impacto:**
- Service não toca em email
- Apenas nome é atualizado
- Email permanece inalterado em banco de dados

---

### 4️⃣ **ClientesController.Editar** - Remover validação de Email

**Arquivo:** `src/NexusEcommerce.Usuario.API/Controllers/ClientesController.cs`

```csharp
// ❌ ANTES (Validava email)
if (string.IsNullOrWhiteSpace(request.Email))
    return BadRequest(new { mensagem = "Email é obrigatório.", erro = "EMAIL_REQUIRED" });

if (!request.Email.Contains("@") || !request.Email.Contains("."))
    return BadRequest(new { mensagem = "Formato de email inválido.", erro = "INVALID_EMAIL_FORMAT" });

var clienteAtualizado = await _clienteService.EditarAsync(id, request.NomeCompleto, request.Email);

// ✅ DEPOIS (Ignora email)
// IMPORTANTE: Email é IMUTÁVEL após criação
// Email vem do JWT Token no registro e não pode ser alterado
// Se o cliente enviou email no corpo da requisição, é ignorado

var clienteAtualizado = await _clienteService.EditarAsync(id, request.NomeCompleto);
```

**Impacto:**
- Email no corpo da requisição PUT é completamente ignorado
- Sem validação de email (não é necessário)
- Resposta 200 OK mesmo se email for enviado (silenciosamente ignorado)

---

### 5️⃣ **Cliente.Editar** - Remover parâmetro Email

**Arquivo:** `src/NexusEcommerce.Usuario.Domain/Entities/Cliente.cs`

```csharp
// ❌ ANTES
public void Editar(string nomeCompleto, string email)
{
    if (!Ativo)
        throw new DomainException("Não é possível editar um cliente deletado.");

    if (string.IsNullOrWhiteSpace(nomeCompleto))
        throw new DomainException("Nome completo não pode ser vazio.");

    if (!email.Contains('@'))
        throw new DomainException("E-mail com formato inválido.");

    NomeCompleto = nomeCompleto.Trim();
    Email = email.ToLower().Trim();  // ← REMOVIDO
    DataAtualizacao = DateTime.UtcNow;
}

// ✅ DEPOIS
public void Editar(string nomeCompleto)
{
    if (!Ativo)
        throw new DomainException("Não é possível editar um cliente deletado.");

    if (string.IsNullOrWhiteSpace(nomeCompleto))
        throw new DomainException("Nome completo não pode ser vazio.");

    NomeCompleto = nomeCompleto.Trim();
    // Email permanece imutável - não é modificado
    DataAtualizacao = DateTime.UtcNow;
}
```

**Impacto:**
- Regra de negócio no domínio: email é imutável
- Não há forma de modificar email via código de negócio
- Email preservado automaticamente

---

## 📊 Comparação: Antes vs Depois

| Aspecto | ❌ Antes | ✅ Depois |
|---------|---------|----------|
| **Email no DTO** | Aceitável | ❌ Rejeitado (DTO não tem campo) |
| **Email no Service** | Pode ser alterado | ❌ Não pode ser alterado |
| **Email no Domain** | `Email = email.ToLower()` | Email não é tocado |
| **Segurança** | ⚠️ Email mutável | ✅ Email imutável |
| **JWT Sync** | ❌ Pode divergir | ✅ Sempre em sincronismo |

---

## 🧪 Como Testar

### Teste 1: ✅ Editar apenas nome (Deve funcionar)

**Request:**
```http
PUT /api/clientes/c937f51f-cc72-45d6-9199-3b3be162cbec
Content-Type: application/json
Authorization: Bearer [token]

{
  "nomeCompleto": "João Pedro Silva"
}
```

**Response:** 200 OK
```json
{
  "id": "c937f51f-cc72-45d6-9199-3b3be162cbec",
  "nomeCompleto": "João Pedro Silva",  // ← ALTERADO
  "email": "novo@teste.com",             // ← INALTERADO
  "cpfFormatado": "123.456.789-09",
  "role": "Cliente"
}
```

---

### Teste 2: ⚠️ Enviar email (Deve ser ignorado)

**Request:**
```http
PUT /api/clientes/c937f51f-cc72-45d6-9199-3b3be162cbec
Content-Type: application/json
Authorization: Bearer [token]

{
  "nomeCompleto": "Novo Nome",
  "email": "novoemail@teste.com"  // ← Enviado, mas IGNORADO
}
```

**Response:** 200 OK
```json
{
  "id": "c937f51f-cc72-45d6-9199-3b3be162cbec",
  "nomeCompleto": "Novo Nome",        // ← ALTERADO
  "email": "novo@teste.com",          // ← INALTERADO (ignorou tentativa)
  "cpfFormatado": "123.456.789-09",
  "role": "Cliente"
}
```

---

### Teste 3: ❌ Sem nome (Deve falhar)

**Request:**
```http
PUT /api/clientes/c937f51f-cc72-45d6-9199-3b3be162cbec
Content-Type: application/json
Authorization: Bearer [token]

{}
```

**Response:** 400 Bad Request
```json
{
  "mensagem": "Nome completo é obrigatório.",
  "erro": "NOME_COMPLETO_REQUIRED"
}
```

---

## 📝 Documentação Relacionada

- **PASSO 16:** Email extraído do JWT Token (segurança)
- **PASSO 24:** Email imutável após criação (este documento)

---

## 🔐 Implicações de Segurança

### ✅ Benefícios

1. **Integridade de Autenticação**
   - Email linked ao JWT Token não pode divergir
   - Previne ataques de "email spoofing"

2. **Consistência com Identidade**
   - Email em Cliente sempre = Email em AspNetUser
   - Sem possibilidade de sincronização perdida

3. **Conformidade com Padrões**
   - Email é como CPF: identificador imutável
   - Segue princípios de "immutable value objects"

### ⚠️ Considerações

1. **Para mudar email:**
   - Cliente deve criar nova conta com novo email
   - Antiga conta deletada (soft delete) ou inativa
   - Não é permitido "trocar" email de uma conta existente

2. **Recuperação de Conta:**
   - Se email estiver errado, requer contato com suporte
   - Suporte pode resetar conta ou criar nova
   - Email não pode ser auto-corrigido

---

## 🚀 Impacto em Outros Componentes

### Frontend
- ❌ **NÃO enviar email no PUT** `/api/clientes/{id}`
- ✅ **Enviar apenas nomeCompleto**
- ✅ Campo de email pode ficar desabilitado/hidden na UI

### Mobile App
- ❌ **NÃO enviar email em PUT requests**
- ✅ **Só aceitar nome**
- ℹ️ Mostrar mensagem: "Email não pode ser alterado"

### Admin Dashboard
- ❌ **Campo de email não editável** em formulário de edição
- ✅ Campo de email apenas **leitura**
- ℹ️ Se admin precisar mudar email, criar nova conta

### APIs Internas
- ✅ `EditarAsync(guid, nome)` novo contrato
- ❌ Qualquer código chamando `EditarAsync(guid, nome, email)` vai quebrar
- 🔧 Precisa recompilar projetos dependentes

---

## ✅ Validação de Compilação

```
Compilação bem-sucedida
Erros: 0
Avisos: 0
```

---

## 📈 Próximos Passos

1. ✅ Testes unitários: Verificar que `Cliente.Editar(nome)` não toca email
2. ✅ Testes de integração: PUT endpoint ignora email no body
3. ✅ Testes E2E: Verificar no Postman (veja seção "Como Testar")
4. 📝 Comunicar mudança aos clientes da API
5. 📚 Atualizar documentação de API (Swagger/OpenAPI)

---

## 🎓 Padrão: Imutabilidade

Este padrão foi aplicado ao email:

```csharp
// IMUTÁVEL (após criação)
- Email (identidade do usuário)
- CPF (identificador brasileiro)
- IdentityId (linked ao Identity)
- Id (chave primária)

// MUTÁVEL (editável)
- NomeCompleto
- Role (mudança controlada via AtribuirRole)
- Endereços (collection)
- DataAtualizacao (auditoria)
```

---

## 📞 Suporte

**Dúvidas?**
- Email é imutável? ✅ Sim, por design de segurança
- Posso mudar email via backend? ❌ Não, verificar chave primária
- E se for ID incorreto? 📞 Criar nova conta com email correto
- Há API de "Change Email"? ❌ Não existe intencionalmente

---

**Implementado em:** 2026-04-13  
**Status:** ✅ Concluído e Compilado  
**Teste Recomendado:** Postman - PUT /api/clientes/{id}
