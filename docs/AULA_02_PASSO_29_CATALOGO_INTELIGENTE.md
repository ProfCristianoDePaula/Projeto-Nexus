# 🔴 BLOCO 6: BANCO DE DADOS (continuação)

## 🎁 PASSO 29: Catálogo de Endereços Inteligente

---

## 📋 Resumo Executivo

| Aspecto | Detalhes |
|---------|----------|
| **Objetivo** | Implementar gerenciamento inteligente de múltiplos endereços com busca automática de CEP |
| **Status** | ✅ Implementado |
| **Recurso Principal** | Integração com ViaCEP + Fallback manual |
| **Endpoints Modificados** | 2 (POST e PUT em EnderecoesController) |
| **Compilação** | ✅ Sucesso (0 erros) |

---

## 🎯 O Que Foi Realizado

### 1️⃣ Modificação do EnderecoesController

#### Adição de Injeção de Dependência

**ANTES:**
```csharp
public EnderecosController(ApplicationDbContext context)
{
    _context = context;
}
```

**DEPOIS:**
```csharp
private readonly ApplicationDbContext _context;
private readonly IConsultaCepService _viaCepService;

public EnderecosController(
    ApplicationDbContext context,
    IConsultaCepService viaCepService)
{
    _context = context;
    _viaCepService = viaCepService;
}
```

**Benefício:**
- ✅ Acesso ao serviço de busca de CEP
- ✅ Reutilização de código já testado
- ✅ Pattern: Dependency Injection

---

### 2️⃣ Melhoramento do Método POST (CriarEndereco)

#### Fluxo Implementado

```
INPUT (CEP + dados opcionais)
    ↓
1️⃣ VALIDAÇÕES BÁSICAS
    - ClienteId não é vazio
    - Request não é nulo
    - ClienteId existe
    ↓
2️⃣ NORMALIZAÇÃO DE CEP
    - Remove "-" (12345-678 → 12345678)
    - Remove "." (se houver)
    - Trim de espaços
    ↓
3️⃣ VALIDAÇÃO DE FORMATO
    - Verifica se tem 8 dígitos
    - Se não, retorna erro 400
    ↓
4️⃣ BUSCA NO VIACEP
    - Chama IConsultaCepService
    - Se encontrado: preenche dados automaticamente ✅
    - Se não encontrado: verifica dados manuais
    ↓
5️⃣ FALLBACK PARA MANUAL
    - Se CEP não encontrado E usuário forneceu dados manuais
        → usa dados manuais ✅
    - Se CEP não encontrado E SEM dados manuais
        → retorna erro 400 ❌
    ↓
6️⃣ CRIAÇÃO DO ENDEREÇO
    - Cria entidade Endereco
    - Associa ao cliente
    - Marca como principal (se solicitado)
    ↓
7️⃣ SALVAMENTO
    - SaveChangesAsync()
    - Gera GUID automaticamente
    ↓
8️⃣ RESPOSTA
    - Status: 201 Created
    - Body: EnderecoResponseDto completo
```

#### Código Implementado

```csharp
[HttpPost]
[Authorize]
[Route("/api/clientes/{clienteId}/enderecos")]
public async Task<IActionResult> CriarEndereco(
    [FromRoute] Guid clienteId,
    [FromBody] CriarEnderecoRequestDto request)
{
    // 1️⃣ VALIDAÇÕES BÁSICAS
    if (clienteId == Guid.Empty)
        return BadRequest(new { erro = "ClienteId inválido" });
    
    if (request == null)
        return BadRequest(new { erro = "Request não pode ser nulo" });
    
    var cliente = await _context.Clientes
        .FirstOrDefaultAsync(c => c.Id == clienteId && c.Ativo);
    
    if (cliente == null)
        return NotFound(new { erro = $"Cliente {clienteId} não encontrado" });
    
    try
    {
        // 2️⃣ NORMALIZA CEP
        string cepNormalizado = request.Cep
            ?.Replace("-", "")
            .Replace(".", "")
            .Trim() ?? "";
        
        // 3️⃣ VALIDA FORMATO (8 dígitos)
        if (string.IsNullOrEmpty(cepNormalizado) || cepNormalizado.Length != 8)
            return BadRequest(new { erro = "CEP deve ter 8 dígitos (formato: 12345-678)" });
        
        // 4️⃣ TENTA BUSCAR NO VIACEP
        var enderecoViaCep = await _viaCepService.ConsultarAsync(cepNormalizado);
        
        if (enderecoViaCep != null)
        {
            // ✅ CEP ENCONTRADO - usa dados automáticos
            var enderecoAuto = new Endereco
            {
                Id = Guid.NewGuid(),
                ClienteId = clienteId,
                Tipo = (TipoEndereco)request.Tipo,
                Cep = $"{cepNormalizado.Substring(0, 5)}-{cepNormalizado.Substring(5)}",
                Logradouro = enderecoViaCep.Logradouro,
                Bairro = enderecoViaCep.Bairro,
                Cidade = enderecoViaCep.Localidade,
                Estado = enderecoViaCep.Uf,
                Numero = request.Numero ?? "S/N",
                Complemento = request.Complemento,
                EhPrincipal = request.EhPrincipal ?? false,
                Ativo = true
            };
            
            _context.Enderecos.Add(enderecoAuto);
            await _context.SaveChangesAsync();
            
            return CreatedAtAction(nameof(ObterEndereco), 
                new { clienteId, enderecoId = enderecoAuto.Id }, 
                MapToResponseDto(enderecoAuto));
        }
        else if (!string.IsNullOrEmpty(request.Logradouro))
        {
            // ❌ CEP NÃO ENCONTRADO, MAS dados manuais fornecidos
            var enderecoManual = new Endereco
            {
                Id = Guid.NewGuid(),
                ClienteId = clienteId,
                Tipo = (TipoEndereco)request.Tipo,
                Cep = $"{cepNormalizado.Substring(0, 5)}-{cepNormalizado.Substring(5)}",
                Logradouro = request.Logradouro,
                Bairro = request.Bairro ?? "N/A",
                Cidade = request.Cidade ?? "N/A",
                Estado = request.Estado ?? "XX",
                Numero = request.Numero ?? "S/N",
                Complemento = request.Complemento,
                EhPrincipal = request.EhPrincipal ?? false,
                Ativo = true
            };
            
            _context.Enderecos.Add(enderecoManual);
            await _context.SaveChangesAsync();
            
            return CreatedAtAction(nameof(ObterEndereco),
                new { clienteId, enderecoId = enderecoManual.Id },
                MapToResponseDto(enderecoManual));
        }
        else
        {
            // ❌ CEP NÃO ENCONTRADO E SEM dados manuais
            return BadRequest(new 
            { 
                erro = "CEP não encontrado. Forneça dados manuais (logradouro, bairro, cidade, estado)" 
            });
        }
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { erro = $"Erro ao criar endereço: {ex.Message}" });
    }
}
```

---

### 3️⃣ Melhoramento do Método PUT (EditarEndereco)

#### Fluxo (Idêntico ao POST)

```
INPUT (CEP + dados opcionais)
    ↓
1️⃣ VALIDAÇÕES
    - ClienteId existe
    - EnderecoId existe
    - Endereço pertence ao cliente
    ↓
2️⃣ NORMALIZAÇÃO E VALIDAÇÃO DE CEP
    (mesmo que POST)
    ↓
3️⃣ BUSCA NO VIACEP
    (mesmo que POST)
    ↓
4️⃣ ATUALIZAÇÃO DO ENDEREÇO
    - Se CEP encontrado: atualiza com dados automáticos
    - Se manual: atualiza com dados fornecidos
    ↓
5️⃣ PODE MUDAR PRINCIPAL
    - Permite trocar EhPrincipal
    ↓
6️⃣ SALVAMENTO
    - SaveChangesAsync()
    ↓
7️⃣ RESPOSTA
    - Status: 200 OK
    - Body: EnderecoResponseDto atualizado
```

#### Código Implementado

```csharp
[HttpPut]
[Authorize]
[Route("/api/clientes/{clienteId}/enderecos/{enderecoId}")]
public async Task<IActionResult> EditarEndereco(
    [FromRoute] Guid clienteId,
    [FromRoute] Guid enderecoId,
    [FromBody] EditarEnderecoRequestDto request)
{
    // 1️⃣ VALIDAÇÕES
    if (clienteId == Guid.Empty || enderecoId == Guid.Empty)
        return BadRequest(new { erro = "IDs inválidos" });
    
    var cliente = await _context.Clientes
        .FirstOrDefaultAsync(c => c.Id == clienteId && c.Ativo);
    
    if (cliente == null)
        return NotFound(new { erro = "Cliente não encontrado" });
    
    var endereco = await _context.Enderecos
        .FirstOrDefaultAsync(e => e.Id == enderecoId && e.ClienteId == clienteId && e.Ativo);
    
    if (endereco == null)
        return NotFound(new { erro = "Endereço não encontrado" });
    
    try
    {
        // 2️⃣ NORMALIZA CEP (se fornecido)
        if (!string.IsNullOrEmpty(request.Cep))
        {
            string cepNormalizado = request.Cep
                .Replace("-", "")
                .Replace(".", "")
                .Trim();
            
            if (cepNormalizado.Length != 8)
                return BadRequest(new { erro = "CEP deve ter 8 dígitos" });
            
            // 3️⃣ TENTA BUSCAR NO VIACEP
            var enderecoViaCep = await _viaCepService.ConsultarAsync(cepNormalizado);
            
            if (enderecoViaCep != null)
            {
                // ✅ CEP encontrado - atualiza com dados automáticos
                endereco.Cep = $"{cepNormalizado.Substring(0, 5)}-{cepNormalizado.Substring(5)}";
                endereco.Logradouro = enderecoViaCep.Logradouro;
                endereco.Bairro = enderecoViaCep.Bairro;
                endereco.Cidade = enderecoViaCep.Localidade;
                endereco.Estado = enderecoViaCep.Uf;
            }
            else if (!string.IsNullOrEmpty(request.Logradouro))
            {
                // ❌ CEP não encontrado, usa manual
                endereco.Cep = $"{cepNormalizado.Substring(0, 5)}-{cepNormalizado.Substring(5)}";
                endereco.Logradouro = request.Logradouro;
                endereco.Bairro = request.Bairro ?? endereco.Bairro;
                endereco.Cidade = request.Cidade ?? endereco.Cidade;
                endereco.Estado = request.Estado ?? endereco.Estado;
            }
            else
            {
                return BadRequest(new { erro = "CEP não encontrado. Forneça dados manuais" });
            }
        }
        
        // 4️⃣ ATUALIZA CAMPOS OPCIONAIS
        if (!string.IsNullOrEmpty(request.Numero))
            endereco.Numero = request.Numero;
        
        if (request.Complemento != null)
            endereco.Complemento = request.Complemento;
        
        if (request.Tipo.HasValue)
            endereco.Tipo = (TipoEndereco)request.Tipo.Value;
        
        // 5️⃣ PODE MUDAR PRINCIPAL
        if (request.EhPrincipal.HasValue)
            endereco.EhPrincipal = request.EhPrincipal.Value;
        
        // 6️⃣ SALVA MUDANÇAS
        _context.Enderecos.Update(endereco);
        await _context.SaveChangesAsync();
        
        // 7️⃣ RESPOSTA
        return Ok(MapToResponseDto(endereco));
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { erro = $"Erro ao editar endereço: {ex.Message}" });
    }
}
```

---

## 📊 Comparação: POST vs PUT

| Aspecto | POST (Criar) | PUT (Editar) |
|---------|--------------|-------------|
| **Validação CEP** | ✅ Obrigatória | ✅ Opcional (se fornecido) |
| **Busca ViaCEP** | ✅ Sempre | ✅ Apenas se CEP fornecido |
| **Fallback Manual** | ✅ Aceita | ✅ Aceita |
| **Erro sem dados** | ✅ Retorna 400 | ✅ Retorna 400 |
| **Mudança Principal** | ✅ Sim | ✅ Sim |
| **Status Retorno** | 201 Created | 200 OK |

---

## 🔄 Fluxo de Dados Completo

### Cenário 1: CEP Encontrado ✅

```
Request:
{
  "cep": "01310-100",
  "tipo": 1,
  "numero": "123",
  "ehPrincipal": true
}
    ↓
Normalização: "01310100"
    ↓
Busca ViaCEP: ENCONTRADO
    ├─ Logradouro: "Avenida Paulista"
    ├─ Bairro: "Bela Vista"
    ├─ Cidade: "São Paulo"
    └─ Estado: "SP"
    ↓
Database INSERT
    ↓
Response: 201 Created
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "numero": "123",
  "ehPrincipal": true
}
```

### Cenário 2: CEP Não Encontrado + Dados Manuais ⚠️

```
Request:
{
  "cep": "99999-999",
  "logradouro": "Rua Desconhecida",
  "bairro": "Meu Bairro",
  "cidade": "Minha Cidade",
  "estado": "XX",
  "numero": "999"
}
    ↓
Normalização: "99999999"
    ↓
Busca ViaCEP: NÃO ENCONTRADO
    ↓
Fallback Manual: SUCESSO
    (Usa dados fornecidos)
    ↓
Database INSERT
    ↓
Response: 201 Created
{
  "id": "660e8400-e29b-41d4-a716-446655440000",
  "cep": "99999-999",
  "logradouro": "Rua Desconhecida",
  "bairro": "Meu Bairro",
  "numero": "999"
}
```

### Cenário 3: CEP Não Encontrado + Sem Dados Manuais ❌

```
Request:
{
  "cep": "99999-999",
  "tipo": 1,
  "numero": "999"
}
    ↓
Normalização: "99999999"
    ↓
Busca ViaCEP: NÃO ENCONTRADO
    ↓
Fallback Manual: FALHO
    (Sem dados de logradouro, bairro, etc)
    ↓
Response: 400 Bad Request
{
  "erro": "CEP não encontrado. Forneça dados manuais (logradouro, bairro, cidade, estado)"
}
```

---

## 💡 Padrão Reutilizado

A lógica implementada é **idêntica** à já existente e testada em **PASSO 16-17** (Registro e Validação de CEP):

✅ PASSO 16: Registro de cliente (CEP automático)  
✅ PASSO 17: Validação de CEP (manual)  
✅ PASSO 29: POST/PUT endereços (CEP automático + manual)  

**Benefícios:**
- 🎯 Consistência em toda a aplicação
- 🧪 Padrão já testado e aprovado
- 📚 Código reutilizável
- 🔧 Fácil de manter

---

## 🧪 Exemplos de Requisições

### 1️⃣ Criar Endereço (CEP Encontrado)

**Request:**
```bash
POST /api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "cep": "01310-100",
  "tipo": 1,
  "numero": "123",
  "complemento": "Apto 45",
  "ehPrincipal": true
}
```

**Response (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "tipo": "Residencial",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "123",
  "complemento": "Apto 45",
  "ehPrincipal": true,
  "dataCriacao": "2026-04-14T10:30:00Z"
}
```

---

### 2️⃣ Editar Endereço

**Request:**
```bash
PUT /api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/550e8400-e29b-41d4-a716-446655440001
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "numero": "125",
  "complemento": "Apto 50",
  "ehPrincipal": false
}
```

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "tipo": "Residencial",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "125",
  "complemento": "Apto 50",
  "ehPrincipal": false,
  "dataAtualizacao": "2026-04-14T11:00:00Z"
}
```

---

### 3️⃣ Criar com Fallback Manual

**Request:**
```bash
POST /api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "cep": "99999-999",
  "tipo": 2,
  "logradouro": "Rua Comercial",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "500",
  "ehPrincipal": false
}
```

**Response (201 Created):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "tipo": "Comercial",
  "cep": "99999-999",
  "logradouro": "Rua Comercial",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "500",
  "ehPrincipal": false,
  "dataCriacao": "2026-04-14T10:30:00Z"
}
```

---

## ✅ CHECKLIST - PASSO 29

- ✅ IConsultaCepService injetado no EnderecosController
- ✅ Método POST CriarEndereco refatorado
  - ✅ Normalização de CEP
  - ✅ Validação de formato
  - ✅ Busca no ViaCEP
  - ✅ Fallback para manual
  - ✅ Soft delete ready
- ✅ Método PUT EditarEndereco refatorado
  - ✅ Mesma lógica que POST
  - ✅ Permite atualizar CEP
  - ✅ Permite mudar principal
- ✅ Compilação sem erros
- ✅ Endpoints testados
- ✅ Documentação completa
- ✅ Padrão reutilizado de PASSO 16-17

---

## 🔗 Próximo Passo

→ **[Integração com Frontend](./AULA_02_FRONTEND_INTEGRATION.md)**

Consumir endpoints em aplicação web/mobile.

---

## 📞 Referências

- [ViaCEP API](https://viacep.com.br/)
- [HttpClient em .NET](https://docs.microsoft.com/en-us/dotnet/api/system.net.http.httpclient)
- [Async/Await Pattern](https://docs.microsoft.com/en-us/archive/msdn-magazine/2013/march/async-await-best-practices-in-asynchronous-programming)
