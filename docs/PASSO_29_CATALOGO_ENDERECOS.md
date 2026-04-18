# PASSO 29 - Catálogo de Endereços (Address Catalog)

## 📋 Resumo Executivo

Implementação de **gerenciamento inteligente de múltiplos endereços** por cliente com:
- ✅ **Busca automática de CEP** via ViaCEP
- ✅ **Fallback para preenchimento manual** quando CEP não encontrado
- ✅ **Criação de catálogo de endereços** (Collection<Endereco>)
- ✅ **Suporte para endereço principal** (EhPrincipal flag)
- ✅ **Filtro por tipo de endereço** (Residencial, Comercial, Cobrança, Entrega, Outro)

**Status:** ✅ **IMPLEMENTADO E COMPILADO**

---

## 🎯 Objetivo

Permitir que clientes tenham múltiplos endereços cadastrados, com busca inteligente de CEP e designação de endereço principal, seguindo a mesma lógica e padrão da busca de CEP no registro inicial do cliente.

---

## 🔄 Mudanças Implementadas

### 1️⃣ **EnderecosController** - Injeção de `IConsultaCepService`

**Arquivo:** `src/NexusEcommerce.Usuario.API/Controllers/EnderecosController.cs`

#### Antes:
```csharp
// Apenas ApplicationDbContext
public EnderecosController(ApplicationDbContext context)
{
    _context = context;
}
```

#### Depois:
```csharp
private readonly IConsultaCepService _viaCepService;

public EnderecosController(ApplicationDbContext context, IConsultaCepService viaCepService)
{
    _context = context;
    _viaCepService = viaCepService;
}
```

**Impacto:**
- Agora o controller tem acesso ao serviço de CEP
- Permite consultar automaticamente os dados de endereço
- Integra ViaCEP com fallback para manual

---

### 2️⃣ **Método `CriarEndereco` (POST)** - Lógica Inteligente de CEP

**Arquivo:** `src/NexusEcommerce.Usuario.API/Controllers/EnderecosController.cs`

#### Fluxo (PASSO 29+):

```csharp
[HttpPost]
public async Task<IActionResult> CriarEndereco(
    [FromRoute] Guid clienteId,
    [FromBody] CriarEnderecoRequestDto request)
{
    // 1. Normaliza o CEP (remove caracteres especiais)
    var cepLimpo = request.Cep.Replace("-", "").Replace(".", "").Trim();
    
    // 2. Valida formato do CEP (deve ter 8 dígitos)
    if (cepLimpo.Length != 8 || !cepLimpo.All(char.IsDigit))
        return BadRequest(...);
    
    // 3. Tenta buscar endereço no ViaCEP
    var enderecoCep = await _viaCepService.BuscarEnderecoPorCepAsync(cepLimpo);
    
    // 4. Se CEP encontrado, usa os dados retornados
    if (enderecoCep != null)
    {
        logradouro = enderecoCep.Logradouro;
        bairro = enderecoCep.Bairro;
        cidade = enderecoCep.Localidade;
        estado = enderecoCep.Uf;
    }
    
    // 5. Se não encontrado e dados manuais incompletos, retorna erro
    else if (campos manuais incompletos)
        return BadRequest("CEP não encontrado. Preencha manual.");
    
    // 6. Cria endereço com dados completos (viaCEP + manual)
    var endereco = new Endereco(
        clienteId: clienteId,
        tipo: (TipoEndereco)request.Tipo,
        cep: cepLimpo,
        logradouro: logradouro,  // ← Preenchido automaticamente ou manual
        bairro: bairro,          // ← Preenchido automaticamente ou manual
        cidade: cidade,          // ← Preenchido automaticamente ou manual
        estado: estado,          // ← Preenchido automaticamente ou manual
        numero: request.Numero,
        complemento: request.Complemento,
        ehPrincipal: request.EhPrincipal
    );
    
    // 7. Adiciona ao catálogo do cliente
    cliente.AdicionarEndereco(endereco);
    
    // 8. Retorna 201 Created
    return CreatedAtAction(...);
}
```

**Impacto:**
- Busca automática de dados do endereço via CEP
- Reduz erro humano de digitação de logradouro, bairro, etc.
- Permite preenchimento manual se CEP não encontrado
- Reusa padrão que já funciona no registro de cliente

---

### 3️⃣ **Método `EditarEndereco` (PUT)** - Mesma Lógica de CEP

**Arquivo:** `src/NexusEcommerce.Usuario.API/Controllers/EnderecosController.cs`

```csharp
[HttpPut("{enderecoId}")]
public async Task<IActionResult> EditarEndereco(
    [FromRoute] Guid clienteId,
    [FromRoute] Guid enderecoId,
    [FromBody] EditarEnderecoRequestDto request)
{
    // Mesmo fluxo inteligente de CEP que CriarEndereco:
    // 1. Normaliza CEP
    // 2. Valida formato
    // 3. Busca no ViaCEP
    // 4. Se encontrado, usa dados
    // 5. Se não encontrado, exige manual
    // 6. Chama endereco.Editar() com dados completos
    // 7. Se request.EhPrincipal, marca como principal
    // 8. Retorna 200 OK
}
```

**Impacto:**
- Atualização de endereço com mesma inteligência
- Consistência com criação
- Pode mudar CEP, logradouro, endereço principal, etc.

---

## 📊 Comparação: Antes vs Depois

| Aspecto | ❌ Antes | ✅ Depois |
|---------|---------|----------|
| **Busca de CEP** | Apenas no registro | Também em ADD/EDIT de endereço |
| **Múltiplos Endereços** | Não suportado | ✅ Suportado via Collection |
| **Fallback Manual** | Apenas no registro | ✅ Em todos os endpoints |
| **Endereço Principal** | Não havia seleção | ✅ EhPrincipal flag |
| **Filtro por Tipo** | Não havia | ✅ GET com ?tipo=0 |
| **Soft Delete** | Não | ✅ Ativo=false |

---

## 🧪 Como Testar

### Teste 1: ✅ Criar Endereço com CEP Válido (Automático)

**Request:**
```http
POST /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos
Content-Type: application/json
Authorization: Bearer [token]

{
  "tipo": 0,                    // Residencial
  "cep": "01310-100",          // CEP São Paulo (Av. Paulista)
  "numero": "1000",
  "complemento": "Apto 101",
  "ehPrincipal": true
}
```

**Response:** 201 Created
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "clienteId": "f60812f9-ad4f-47e5-ba54-99fffba6d1ee",
  "tipo": 0,
  "tipoNome": "Residencial",
  "cep": "01310100",
  "logradouro": "Avenida Paulista",        // ← Preenchido automaticamente
  "bairro": "Bela Vista",                 // ← Preenchido automaticamente
  "cidade": "São Paulo",                  // ← Preenchido automaticamente
  "estado": "SP",                         // ← Preenchido automaticamente
  "numero": "1000",
  "complemento": "Apto 101",
  "ehPrincipal": true,
  "ativo": true,
  "dataCriacao": "2026-04-14T10:30:00Z",
  "dataAtualizacao": "2026-04-14T10:30:00Z"
}
```

---

### Teste 2: ⚠️ Criar Endereço com CEP Não Encontrado (Fallback Manual)

**Request:**
```http
POST /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos
Content-Type: application/json
Authorization: Bearer [token]

{
  "tipo": 1,                    // Comercial
  "cep": "99999-999",          // CEP inválido/inexistente
  "numero": "500"
  // Sem dados manuais → vai falhar
}
```

**Response:** 400 Bad Request
```json
{
  "mensagem": "CEP não encontrado no ViaCEP. Preencha os dados manuais: Logradouro, Bairro, Cidade e Estado.",
  "erro": "CEP_NOT_FOUND_MANUAL_REQUIRED",
  "cep": "99999-999"
}
```

---

### Teste 3: ✅ Criar Endereço com CEP Não Encontrado + Dados Manuais

**Request:**
```http
POST /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos
Content-Type: application/json
Authorization: Bearer [token]

{
  "tipo": 1,                    // Comercial
  "cep": "88888-888",          // CEP não encontrado
  "logradouro": "Rua Fictícia", // ← Preenchido manualmente
  "bairro": "Bairro Manual",   // ← Preenchido manualmente
  "cidade": "Cidade Manual",   // ← Preenchido manualmente
  "estado": "XX",              // ← Preenchido manualmente
  "numero": "999",
  "complemento": null,
  "ehPrincipal": false
}
```

**Response:** 201 Created
```json
{
  "id": "...",
  "cep": "88888888",
  "logradouro": "Rua Fictícia",     // ← Dados manuais preservados
  "bairro": "Bairro Manual",
  "cidade": "Cidade Manual",
  "estado": "XX",
  "numero": "999",
  ...
}
```

---

### Teste 4: ✅ Listar Endereços do Cliente

**Request:**
```http
GET /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos
Authorization: Bearer [token]
```

**Response:** 200 OK
```json
[
  {
    "id": "...",
    "tipo": 0,
    "tipoNome": "Residencial",
    "ehPrincipal": true,     // ← Principal aparece primeiro
    "cep": "01310100",
    "logradouro": "Avenida Paulista",
    ...
  },
  {
    "id": "...",
    "tipo": 1,
    "tipoNome": "Comercial",
    "ehPrincipal": false,
    "cep": "88888888",
    ...
  }
]
```

---

### Teste 5: ✅ Listar Endereços com Filtro por Tipo

**Request:**
```http
GET /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos?tipo=0
Authorization: Bearer [token]
```

**Response:** 200 OK (apenas Residencial)
```json
[
  {
    "tipo": 0,
    "tipoNome": "Residencial",
    ...
  }
]
```

---

### Teste 6: ✅ Obter Endereço Específico

**Request:**
```http
GET /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos/550e8400-e29b-41d4-a716-446655440000
Authorization: Bearer [token]
```

**Response:** 200 OK
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "logradouro": "Avenida Paulista",
  ...
}
```

---

### Teste 7: ✅ Atualizar Endereço (com CEP Automático)

**Request:**
```http
PUT /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos/550e8400-e29b-41d4-a716-446655440000
Content-Type: application/json
Authorization: Bearer [token]

{
  "tipo": 0,
  "cep": "20040021",          // CEP Rua Ouvidor, Rio de Janeiro
  "numero": "200",
  "ehPrincipal": false
}
```

**Response:** 200 OK
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "cep": "20040021",
  "logradouro": "Rua Ouvidor",        // ← Atualizado via ViaCEP
  "bairro": "Centro",                 // ← Atualizado via ViaCEP
  "cidade": "Rio de Janeiro",         // ← Atualizado via ViaCEP
  "estado": "RJ",                     // ← Atualizado via ViaCEP
  "numero": "200",
  "ehPrincipal": false
}
```

---

### Teste 8: ✅ Deletar Endereço (Soft Delete)

**Request:**
```http
DELETE /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos/550e8400-e29b-41d4-a716-446655440000
Authorization: Bearer [token]
```

**Response:** 204 No Content

**Verificação (GET):**
```http
GET /api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos
```
→ Endereço deletado não aparece na lista (Ativo=false)

---

## 📝 Endpoints Implementados

### POST /api/clientes/{clienteId}/enderecos
- **Responsabilidade:** Criar novo endereço
- **Autenticação:** Requerida
- **Status:** 201 Created
- **Lógica:** CEP automático + fallback manual + principal

### GET /api/clientes/{clienteId}/enderecos
- **Responsabilidade:** Listar todos os endereços
- **Filtro:** ?tipo=0 (opcional)
- **Status:** 200 OK
- **Ordenação:** Principal primeiro, depois por data criação

### GET /api/clientes/{clienteId}/enderecos/{enderecoId}
- **Responsabilidade:** Obter endereço específico
- **Status:** 200 OK ou 404 NotFound
- **Segurança:** Valida propriedade (ClienteId)

### PUT /api/clientes/{clienteId}/enderecos/{enderecoId}
- **Responsabilidade:** Atualizar endereço
- **Status:** 200 OK ou 404 NotFound
- **Lógica:** CEP automático + fallback manual

### DELETE /api/clientes/{clienteId}/enderecos/{enderecoId}
- **Responsabilidade:** Deletar endereço (soft delete)
- **Status:** 204 No Content
- **Efeito:** Ativo=false

---

## 🔐 Regras de Negócio Implementadas

### 1. **CEP Automático**
- ✅ Se CEP válido e encontrado no ViaCEP → usa dados retornados
- ✅ Se CEP válido mas não encontrado → exige preenchimento manual
- ✅ Normaliza CEP (remove -, .)
- ✅ Valida formato (8 dígitos)

### 2. **Endereço Principal**
- ✅ Apenas 1 endereço principal por tipo
- ✅ Se novo endereço marcado como principal → remove flag dos outros do mesmo tipo
- ✅ Campo EhPrincipal é opcional (padrão: false)

### 3. **Propriedade e Segurança**
- ✅ ClienteId na URL valida propriedade
- ✅ Soft delete (Ativo=false) preserva dados
- ✅ Apenas endereços ativos retornados

### 4. **Validações**
- ✅ ClienteId e EnderecoId devem ser Guid válidos
- ✅ Tipo deve estar entre 0-4 (TipoEndereco enum)
- ✅ CEP obrigatório e com formato válido
- ✅ Número obrigatório
- ✅ Cliente deve existir e estar ativo

---

## 🚀 Arquitetura da Solução

```
ClientesController (PASSO 24-26)
    ↓
ClienteService (PASSO 29+)
    ├→ AdicionarEnderecoAsync
    ├→ ListarEnderecosAsync
    ├→ ObterEnderecoPrincipalAsync
    ├→ AtualizarEnderecoAsync
    └→ DeletarEnderecoAsync

EnderecosController (PASSO 27 → PASSO 29+ Enhanced)
    ├→ POST /enderecos
    │   └→ IConsultaCepService.BuscarEnderecoPorCepAsync ← CEP automático
    ├→ GET /enderecos
    ├→ GET /enderecos/{id}
    ├→ PUT /enderecos/{id}
    │   └→ IConsultaCepService.BuscarEnderecoPorCepAsync ← CEP automático
    └→ DELETE /enderecos/{id}
```

---

## 📊 Dados Armazenados

**Tabela Enderecos:**
```sql
CREATE TABLE Enderecos (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    ClienteId UNIQUEIDENTIFIER FOREIGN KEY → Clientes(Id),
    Tipo INT (0=Residencial, 1=Comercial, 2=Cobrança, 3=Entrega, 4=Outro),
    Cep NVARCHAR(8),
    Logradouro NVARCHAR(100),
    Numero NVARCHAR(20),
    Bairro NVARCHAR(50),
    Cidade NVARCHAR(50),
    Estado NVARCHAR(2),
    Complemento NVARCHAR(100),
    EhPrincipal BIT,
    Ativo BIT,
    DataCriacao DATETIME2,
    DataAtualizacao DATETIME2
)
```

---

## ✅ Validação de Compilação

```
Compilação bem-sucedida
Erros: 0
Avisos: 0
```

---

## 📈 Próximos Passos

1. ✅ Lógica de CEP implementada em CriarEndereco
2. ✅ Lógica de CEP implementada em EditarEndereco
3. ⏳ **Testes em Postman:** Validar 8 cenários de teste
4. ⏳ **Testes de integração:** Múltiplos endereços, filtros, principal
5. ⏳ **Testes E2E:** Fluxo completo cliente → endereço
6. ⏳ **Documentação OpenAPI/Swagger:** Atualizar endpoints
7. ⏳ **Comunicar ao Frontend:** Novos endpoints e comportamento

---

## 🎓 Padrões Utilizados

### Design Pattern: **Smart Data Entry with Fallback**
```
User Input → Validate Format → Try External API
                                    ↓ Found
                                  Use It
                                    ↓ Not Found
                                  Require Manual Entry
```

### Mesmo padrão utilizado em:
- ✅ PASSO 16: Registro de cliente (CEP automático)
- ✅ PASSO 29: Criação de endereço (CEP automático) ← NEW
- ✅ PASSO 29: Atualização de endereço (CEP automático) ← NEW

---

## 📞 Suporte

**Dúvidas?**
- CEP é obrigatório? ✅ Sim
- Posso preenchimento manual sempre? ❌ Não, só se CEP não encontrado
- Quantos endereços por cliente? ✅ Ilimitado
- Posso ter vários principais? ❌ Não, apenas 1 por tipo
- É soft delete? ✅ Sim, dados preservados (Ativo=false)
- Posso reativar? ✅ Sim, via serviço (implementar se necessário)

---

**Implementado em:** 2026-04-14  
**Status:** ✅ Compilado com Sucesso  
**Build:** 0 Erros, 0 Avisos  
**Teste Recomendado:** Postman - POST, GET, PUT, DELETE de endereços
