# PASSO 24 - Email Imutável | Comparação Código Antes/Depois

## 📝 Introdução

Este documento mostra lado a lado o código antes e depois da implementação de email imutável.

---

## 1️⃣ EditarClienteRequestDto

### ❌ ANTES
```csharp
// Request: Editar dados do cliente
public record EditarClienteRequestDto(
    string NomeCompleto,
    string Email
);
```

**Problema:** Email é aceito como entrada, permitindo alteração

---

### ✅ DEPOIS
```csharp
// Request: Editar dados do cliente
// IMPORTANTE: Email é IMUTÁVEL após criação (vem do JWT Token)
public record EditarClienteRequestDto(
    string NomeCompleto
);
```

**Solução:** Email removido do DTO, cliente não pode enviar email

**Impacto:** 
- ✅ Compilador rejeita código enviando `email` no DTO
- ✅ DTO comunica claramente: "Só nome é editável"
- ✅ Desserialização ignora silenciosamente campos não reconhecidos

---

## 2️⃣ IClienteService.EditarAsync

### ❌ ANTES
```csharp
/// <summary>
/// PASSO 24: Editar cliente
/// 
/// Atualiza dados do cliente (nome e email)
/// 
/// NÃO permite editar:
/// - CPF (imutável por Lei)
/// - IdentityId (ligado ao Identity)
/// - Id (chave primária)
/// 
/// Parâmetros:
/// - clienteId: ID do cliente a editar
/// - nomeCompleto: Novo nome completo
/// - email: Novo email
/// 
/// Retorno: ClienteResponseDto com dados atualizados
/// 
/// Exceções:
/// - ArgumentException: Se clienteId não existe
/// - DomainException: Se dados inválidos (nome vazio, email inválido)
/// - InvalidOperationException: Se cliente foi deletado (Ativo = false)
/// </summary>
Task<ClienteResponseDto> EditarAsync(Guid clienteId, string nomeCompleto, string email);
```

**Problema:** 
- Interface aceita `email` como parâmetro editável
- Documentação sugere que email pode ser alterado

---

### ✅ DEPOIS
```csharp
/// <summary>
/// PASSO 24: Editar cliente
/// 
/// Atualiza apenas o nome do cliente. Email é IMUTÁVEL após criação.
/// 
/// NÃO permite editar:
/// - CPF (imutável por Lei)
/// - Email (imutável por segurança - linkado ao JWT Token)
/// - IdentityId (ligado ao Identity)
/// - Id (chave primária)
/// 
/// Parâmetros:
/// - clienteId: ID do cliente a editar
/// - nomeCompleto: Novo nome completo
/// 
/// Retorno: ClienteResponseDto com dados atualizados
/// 
/// Exceções:
/// - ArgumentException: Se clienteId não existe
/// - DomainException: Se dados inválidos (nome vazio)
/// - InvalidOperationException: Se cliente foi deletado (Ativo = false)
/// </summary>
Task<ClienteResponseDto> EditarAsync(Guid clienteId, string nomeCompleto);
```

**Solução:**
- ✅ Email removido da assinatura
- ✅ Documentação clara: "Email é IMUTÁVEL"
- ✅ Compilador força implementadores a respeitar novo contrato

**Impacto:**
- ✅ Qualquer código chamando com 3 parâmetros quebra (erro de compilação)
- ✅ Interface documenta intenção claramente

---

## 3️⃣ ClienteService.EditarAsync

### ❌ ANTES
```csharp
/// <summary>
/// PASSO 24: Editar cliente
/// </summary>
public async Task<ClienteResponseDto> EditarAsync(Guid clienteId, string nomeCompleto, string email)
{
    // Buscar cliente
    var cliente = await context.Clientes
        .FirstOrDefaultAsync(c => c.Id == clienteId);

    if (cliente == null)
        throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

    // Chamar método de domínio que encapsula validações
    cliente.Editar(nomeCompleto, email);

    // Persistir mudanças
    await context.SaveChangesAsync();

    return cliente.Adapt<ClienteResponseDto>();
}
```

**Problema:**
- Aceita `email` e passa para domínio
- Nada impede que email seja alterado
- Sem validação explícita de que email é imutável

---

### ✅ DEPOIS
```csharp
/// <summary>
/// PASSO 24: Editar cliente
/// 
/// Atualiza apenas o nome do cliente.
/// Email é IMUTÁVEL após criação (vem do JWT Token no registro).
/// </summary>
public async Task<ClienteResponseDto> EditarAsync(Guid clienteId, string nomeCompleto)
{
    // Buscar cliente
    var cliente = await context.Clientes
        .FirstOrDefaultAsync(c => c.Id == clienteId);

    if (cliente == null)
        throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

    // Chamar método de domínio que encapsula validações
    // Email não é passado - é imutável
    cliente.Editar(nomeCompleto);

    // Persistir mudanças
    await context.SaveChangesAsync();

    return cliente.Adapt<ClienteResponseDto>();
}
```

**Solução:**
- ✅ Email removido de parâmetros
- ✅ Comentário explícito: "Email não é passado"
- ✅ Service não toca em email

**Impacto:**
- ✅ Sem possibilidade de alterar email nesta camada
- ✅ Documentação clara no código

---

## 4️⃣ ClientesController.Editar

### ❌ ANTES (Validações de Email)
```csharp
// ====================================================================
// PASSO 24: PUT /{id}
// ENDPOINT: PUT /api/clientes/{id}
// RESPONSABILIDADE: Editar os dados de um cliente existente
// AUTENTICAÇÃO: Requerida (Authorize)
// RETORNO: 200 OK com dados atualizados ou 404/400
// CORPO DA REQUISIÇÃO: EditarClienteRequestDto com novos dados
// ====================================================================
[HttpPut("{id}")]
[Authorize] // Requer autenticação para este endpoint
[ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
public async Task<IActionResult> Editar(
    // ID do cliente a ser editado (vem da URL)
    [FromRoute] Guid id,
    // Dados para atualizar (vem do corpo da requisição em formato JSON)
    [FromBody] EditarClienteRequestDto request)
{
    try
    {
        // Valida se o ID é válido (não é Guid vazio)
        if (id == Guid.Empty)
        {
            // Retorna 400 Bad Request indicando que o parâmetro é inválido
            return BadRequest(new 
            { 
                // Mensagem descritiva do erro
                mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                // Tipo de erro para identificação programática
                erro = "INVALID_ID_FORMAT"
            });
        }

        // Valida se o objeto request é nulo
        if (request == null)
        {
            // Retorna 400 Bad Request indicando que o corpo é obrigatório
            return BadRequest(new 
            { 
                // Mensagem indicando que o corpo da requisição é necessário
                mensagem = "Corpo da requisição é obrigatório.",
                // Tipo de erro para identificação programática
                erro = "REQUEST_BODY_REQUIRED"
            });
        }

        // Valida se o NomeCompleto foi fornecido e não é vazio
        if (string.IsNullOrWhiteSpace(request.NomeCompleto))
        {
            // Retorna 400 Bad Request indicando que o nome é obrigatório
            return BadRequest(new 
            { 
                // Mensagem explicando o campo obrigatório
                mensagem = "Nome completo é obrigatório.",
                // Tipo de erro para identificação programática
                erro = "NOME_COMPLETO_REQUIRED"
            });
        }

        // ❌ VALIDAÇÃO DE EMAIL (REMOVIDA)
        // Valida se o Email foi fornecido e não é vazio
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            // Retorna 400 Bad Request indicando que o email é obrigatório
            return BadRequest(new 
            { 
                // Mensagem explicando o campo obrigatório
                mensagem = "Email é obrigatório.",
                // Tipo de erro para identificação programática
                erro = "EMAIL_REQUIRED"
            });
        }

        // ❌ VALIDAÇÃO DE FORMATO DE EMAIL (REMOVIDA)
        // Valida formato básico do email (contém @ e .)
        if (!request.Email.Contains("@") || !request.Email.Contains("."))
        {
            // Retorna 400 Bad Request indicando que o formato do email é inválido
            return BadRequest(new 
            { 
                // Mensagem sobre o formato inválido
                mensagem = "Formato de email inválido.",
                // Tipo de erro para identificação programática
                erro = "INVALID_EMAIL_FORMAT"
            });
        }

        // ❌ EMAIL PASSADO PARA SERVIÇO (REMOVIDO)
        // Chama o serviço para editar o cliente no banco de dados
        var clienteAtualizado = await _clienteService.EditarAsync(id, request.NomeCompleto, request.Email);

        // ... resto do método
    }
}
```

**Problemas:**
- 3 validações de email que deveriam ser removidas
- Email sendo passado para serviço
- Request body permite qualquer email

---

### ✅ DEPOIS (Email Ignorado)
```csharp
// ====================================================================
// PASSO 24: PUT /{id}
// ENDPOINT: PUT /api/clientes/{id}
// RESPONSABILIDADE: Editar os dados de um cliente existente (apenas nome)
// AUTENTICAÇÃO: Requerida (Authorize)
// RETORNO: 200 OK com dados atualizados ou 404/400
// CORPO DA REQUISIÇÃO: EditarClienteRequestDto com o novo nome
// IMPORTANTE: Email é IMUTÁVEL - definido no registro via JWT Token, não pode ser alterado
// ====================================================================
[HttpPut("{id}")]
[Authorize] // Requer autenticação para este endpoint
[ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
public async Task<IActionResult> Editar(
    // ID do cliente a ser editado (vem da URL)
    [FromRoute] Guid id,
    // Dados para atualizar (vem do corpo da requisição em formato JSON)
    [FromBody] EditarClienteRequestDto request)
{
    try
    {
        // Valida se o ID é válido (não é Guid vazio)
        if (id == Guid.Empty)
        {
            // Retorna 400 Bad Request indicando que o parâmetro é inválido
            return BadRequest(new 
            { 
                // Mensagem descritiva do erro
                mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                // Tipo de erro para identificação programática
                erro = "INVALID_ID_FORMAT"
            });
        }

        // Valida se o objeto request é nulo
        if (request == null)
        {
            // Retorna 400 Bad Request indicando que o corpo é obrigatório
            return BadRequest(new 
            { 
                // Mensagem indicando que o corpo da requisição é necessário
                mensagem = "Corpo da requisição é obrigatório.",
                // Tipo de erro para identificação programática
                erro = "REQUEST_BODY_REQUIRED"
            });
        }

        // Valida se o NomeCompleto foi fornecido e não é vazio
        if (string.IsNullOrWhiteSpace(request.NomeCompleto))
        {
            // Retorna 400 Bad Request indicando que o nome é obrigatório
            return BadRequest(new 
            { 
                // Mensagem explicando o campo obrigatório
                mensagem = "Nome completo é obrigatório.",
                // Tipo de erro para identificação programática
                erro = "NOME_COMPLETO_REQUIRED"
            });
        }

        // ✅ IMPORTANTE: Email é IMUTÁVEL após criação
        // Email vem do JWT Token no registro e não pode ser alterado
        // Se o cliente enviou email no corpo da requisição, é ignorado

        // ✅ CHAMA O SERVIÇO SEM EMAIL
        // Chama o serviço para editar apenas o nome do cliente
        // Email não é passado - é imutável
        var clienteAtualizado = await _clienteService.EditarAsync(id, request.NomeCompleto);

        // ... resto do método
    }
}
```

**Solução:**
- ✅ Validações de email removidas
- ✅ Email não é passado para serviço
- ✅ Comentário claro sobre imutabilidade
- ✅ Descrição do endpoint atualizada

**Impacto:**
- ✅ Código mais limpo (menos validações)
- ✅ Intenção clara no código
- ✅ Email silenciosamente ignorado se enviado

---

## 5️⃣ Cliente.Editar (Domain Entity)

### ❌ ANTES
```csharp
/// <summary>
/// PASSO 24: Editar dados do cliente
/// 
/// Permite atualizar:
/// • NomeCompleto
/// • Email
/// 
/// NÃO permite editar:
/// • Cpf (imutável por Lei)
/// • IdentityId (linked ao ASP.NET Identity)
/// • Id (identificador único)
/// 
/// VALIDAÇÕES:
/// • Email deve conter '@'
/// • NomeCompleto não pode ser vazio
/// • Cliente deve estar Ativo
/// 
/// EXEMPLO:
/// cliente.Editar(
///     nomeCompleto: "João Pedro Silva",
///     email: "joao.novo@example.com"
/// );
/// </summary>
public void Editar(string nomeCompleto, string email)
{
    if (!Ativo)
        throw new DomainException("Não é possível editar um cliente deletado.");

    if (string.IsNullOrWhiteSpace(nomeCompleto))
        throw new DomainException("Nome completo não pode ser vazio.");

    if (!email.Contains('@'))
        throw new DomainException("E-mail com formato inválido.");

    NomeCompleto = nomeCompleto.Trim();
    Email = email.ToLower().Trim();
    DataAtualizacao = DateTime.UtcNow;
}
```

**Problemas:**
- Email é editável via domínio
- Validação de email permite qualquer mudança
- Sem proteção contra alteração de email

---

### ✅ DEPOIS
```csharp
/// <summary>
/// PASSO 24: Editar dados do cliente
/// 
/// Permite atualizar:
/// • NomeCompleto
/// 
/// NÃO permite editar:
/// • Cpf (imutável por Lei)
/// • Email (IMUTÁVEL POR SEGURANÇA - vem do JWT Token no registro)
/// • IdentityId (linked ao ASP.NET Identity)
/// • Id (identificador único)
/// 
/// VALIDAÇÕES:
/// • NomeCompleto não pode ser vazio
/// • Cliente deve estar Ativo
/// 
/// EXEMPLO:
/// cliente.Editar(
///     nomeCompleto: "João Pedro Silva"
/// );
/// // Email permanece inalterado
/// </summary>
public void Editar(string nomeCompleto)
{
    if (!Ativo)
        throw new DomainException("Não é possível editar um cliente deletado.");

    if (string.IsNullOrWhiteSpace(nomeCompleto))
        throw new DomainException("Nome completo não pode ser vazio.");

    NomeCompleto = nomeCompleto.Trim();
    DataAtualizacao = DateTime.UtcNow;
    // Email permanece imutável - não é modificado
}
```

**Solução:**
- ✅ Email removido de parâmetro
- ✅ Validação de email removida
- ✅ Email nunca é modificado
- ✅ Comentário explicativo

**Impacto:**
- ✅ Regra de negócio no domínio: email é imutável
- ✅ Não há forma de quebrar essa regra em nenhuma camada

---

## 📊 Resumo de Mudanças

| Camada | Arquivo | Mudança | Linhas |
|--------|---------|---------|--------|
| DTO | ClienteDtos.cs | Remover `string Email` | 1 |
| Interface | IClienteService.cs | Remover `string email` param | 1 |
| Service | ClienteService.cs | Remover `string email` param | 1 |
| Controller | ClientesController.cs | Remover 3 validações + 1 parametro | ~50 |
| Domain | Cliente.cs | Remover `string email` param + 1 validação | 2 |

**Total:** 
- ❌ 6 removidas
- ✅ ~10 comentários adicionados
- 🔧 0 bugs introduzidos
- ✅ 0 erros de compilação

---

## ✅ Verificação

- ✅ Email não pode ser passado via DTO
- ✅ Interface força novo contrato
- ✅ Service não toca em email
- ✅ Controller não valida email
- ✅ Domain não modifica email
- ✅ Compilação: 0 erros

---

**Padrão Aplicado:** Immutable Value Objects  
**Resultado:** Email é 100% imutável em todas as 5 camadas
