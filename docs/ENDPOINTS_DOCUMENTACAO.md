# 📋 Documentação - Endpoints de Cadastro com Validação de CEP

## Visão Geral

Sistema de registro em **3 etapas** com validação inteligente de CEP e suporte a dados manuais como fallback.

```
┌─────────────────────────────────────────────────────────────────┐
│ FLUXO DE CADASTRO (3 ETAPAS)                                    │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│ 1️⃣ REGISTRAR (AuthController)                                  │
│    POST /api/auth/registrar                                     │
│    └─ Cria IdentityUser (autenticação apenas)                  │
│    └─ Retorna: accessToken, refreshToken                       │
│                                                                  │
│ 2️⃣ VALIDAR CEP (ClientesController) ⬅️ PASSO 16               │
│    POST /api/clientes/validar-cep                              │
│    └─ Consulta ViaCEP                                          │
│    └─ Retorna: PrecisaDadosManual flag                        │
│    └─ Determina se frontend precisa mostrar campos manuais    │
│                                                                  │
│ 3️⃣ COMPLETAR PERFIL (ClientesController) ⬅️ PASSO 17         │
│    POST /api/clientes/completar-perfil                         │
│    └─ Validação inteligente (fast-fail)                        │
│    └─ Usa dados ViaCEP ou manual conforme necessário           │
│    └─ Cria Cliente com endereço completo                       │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

---

## 🔍 PASSO 16: Validar CEP

### Endpoint
```
POST /api/clientes/validar-cep
Autorização: [AllowAnonymous] - CEP é dado público
```

### Descrição
Consulta ViaCEP e determina se o endereço está completo ou se precisa de dados manuais.

### Validações
- ✅ CEP deve ter **EXATOS 8 dígitos numéricos**
- ✅ Remove automaticamente: espaços, hífens, caracteres especiais
- ✅ Consulta API externa ViaCEP com timeout de 5 segundos
- ✅ Sempre retorna 200 OK (nunca 5xx) - permite fallback manual

### Requisição

```json
POST /api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "01310100"
}
```

### Exemplos de CEP Válidos
```
✅ "01310100"       (sem formatação)
✅ "01310-100"      (com hífen - remove automaticamente)
✅ "01310 100"      (com espaço - remove automaticamente)
✅ "17200000"       (CEP incompleto - retorna PrecisaDadosManual=true)
✅ "00000000"       (CEP não encontrado - retorna PrecisaDadosManual=true)
```

### Exemplos de CEP Inválidos
```
❌ "1720000"        (7 dígitos - falta 1)
❌ "172000001"      (9 dígitos - sobra 1)
❌ "17200-00"       (8 caracteres mas só 6 dígitos)
❌ ""               (vazio)
❌ "ABCDEFGH"       (não tem dígitos)
```

---

### Resposta - Cenário 1: CEP Completo ✅

**CEP: 01310100 (Avenida Paulista, São Paulo)**

```json
HTTP/1.1 200 OK
Content-Type: application/json

{
  "valido": true,
  "cep": "01310100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "localidade": "São Paulo",
  "uf": "SP",
  "precisaDadosManual": false,
  "mensagem": null
}
```

**O que fazer no Frontend:**
```javascript
if (response.precisaDadosManual === false) {
  // Mostrar apenas: NomeCompleto, Cpf, NumeroEndereco
  // Rua/Bairro/Cidade/UF virão do ViaCEP automaticamente
  mostrarCamposBasicos();
} 
```

---

### Resposta - Cenário 2: CEP Incompleto ⚠️

**CEP: 17200000 (Iguape, SP - só tem cidade)**

```json
HTTP/1.1 200 OK
Content-Type: application/json

{
  "valido": true,
  "cep": "17200000",
  "logradouro": null,
  "bairro": null,
  "localidade": "Iguape",
  "uf": "SP",
  "precisaDadosManual": true,
  "mensagem": "Informe a rua, bairro, cidade e UF manualmente"
}
```

**O que fazer no Frontend:**
```javascript
if (response.precisaDadosManual === true) {
  // Mostrar TODOS os campos:
  // NomeCompleto, Cpf, NumeroEndereco, Logradouro, Bairro, Localidade, Uf
  mostrarCamposCompletos();
  
  // Pré-preencher o que ViaCEP retornou (se houver)
  if (response.localidade) {
    formCidade.value = response.localidade;
  }
  if (response.uf) {
    formEstado.value = response.uf;
  }
}
```

---

### Resposta - Cenário 3: CEP Não Encontrado ❌

**CEP: 00000000 (inválido)**

```json
HTTP/1.1 200 OK
Content-Type: application/json

{
  "valido": false,
  "cep": "00000000",
  "logradouro": null,
  "bairro": null,
  "localidade": "",
  "uf": "",
  "precisaDadosManual": true,
  "mensagem": "Não foi possível localizar o CEP informado. Informe manualmente a rua, bairro, cidade e UF."
}
```

---

### Resposta - Cenário 4: Formato Inválido ❌

**CEP: 1720000 (7 dígitos)**

```json
HTTP/1.1 400 Bad Request
Content-Type: application/json

{
  "erro": "CEP deve conter exatos 8 dígitos numéricos. Exemplo: 01310100"
}
```

---

### Tabela de Respostas

| CEP | Valido | PrecisaDadosManual | Motivo |
|-----|--------|-------------------|--------|
| 01310100 | true | false | ViaCEP retorna endereço completo |
| 17200000 | true | true | ViaCEP retorna só cidade/UF (sem rua/bairro) |
| 00000000 | false | true | ViaCEP não encontra o CEP |
| 1720000 | - | - | ❌ 400 Bad Request (formato inválido) |

---

---

## ⚡ PASSO 17: Completar Perfil com Fast-Fail Validation

### Endpoint
```
POST /api/clientes/completar-perfil
Autorização: [Authorize] - Apenas usuários autenticados (precisa de JWT)
```

### Descrição
Cria o cliente com dados pessoais e endereço. Implementa **validação inteligente (fast-fail)** que adapta regras conforme o resultado de `/validar-cep`.

### Fluxo de Validação (Fast-Fail)

```
┌─────────────────────────────────────────────────────────────┐
│ PASSO 1: Validar CEP (8 dígitos)                           │
└─────────────────────────────────────────────────────────────┘
                           ↓
              ✅ Formato OK?    ❌ Erro
                 ↓                 ↓
                 │         ┌───────────────────────┐
                 │         │ 400 Bad Request       │
                 │         │ "CEP inválido"        │
                 │         └───────────────────────┘
                 │
┌────────────────┴────────────────────────────────────────────┐
│ PASSO 2: Consultar ViaCEP internamente                     │
└──────────────────────────────────────────────────────────────┘
                           ↓
           ┌───────────────┴────────────────┐
           ↓                                ↓
    CEP Completo                    CEP Incompleto/
    (tem logradouro)                não encontrado
           ↓                                ↓
   ┌───────────┐                  ┌────────────────────┐
   │ PASSO 3a: │                  │ PASSO 3b:          │
   │ USAR      │                  │ FAST-FAIL VALIDATION│
   │ ViaCEP    │                  │ Validar dados      │
   │ IGNORAR   │                  │ manuais            │
   │ dados     │                  │                    │
   │ manuais   │                  │ Logradouro? ✅    │
   └─────┬─────┘                  │ Bairro?      ✅    │
         │                         │ Localidade?  ✅    │
         │                         │ Uf?          ✅    │
         │                         │                    │
         │                         │ Se falta algum:    │
         │                         │ 400 Bad Request    │
         │                         └──────┬─────────────┘
         │                                │
         │                 ┌──────────────┴──────────────┐
         │                 ↓                              ↓
         │          ✅ Válido               ❌ Faltando dados
         │            (use dados                (400 Bad Request)
         │             manuais)
         │                 │
    ┌────┴──────────────────┤
    │                        │
    ↓                        ↓
┌──────────────────────────────────┐
│ PASSO 4: Criar Cliente          │
│ (dados mescláados/completos)    │
└────────────────┬─────────────────┘
                 ↓
          ✅ 200 OK
          Cliente criado
```

---

### Requisição

```json
POST /api/clientes/completar-perfil
Authorization: Bearer <access_token>
Content-Type: application/json

{
  "nomeCompleto": "João Silva Santos",
  "cpf": "12345678900",
  "cep": "01310100",
  "numeroEndereco": "100",
  "logradouro": null,
  "bairro": null,
  "localidade": null,
  "uf": null
}
```

---

### Exemplo 1: CEP Completo (ViaCEP)

**Cenário:** CEP 01310100 (Avenida Paulista)

```json
POST /api/clientes/completar-perfil
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "nomeCompleto": "João Silva",
  "cpf": "12345678900",
  "cep": "01310100",
  "numeroEndereco": "100"
  // Sem dados manuais (optional) - ViaCEP fornece tudo
}
```

**Resposta (200 OK):**
```json
{
  "mensagem": "Perfil completado com sucesso!",
  "dados": {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "nomeCompleto": "João Silva",
    "email": "joao@example.com",
    "cpfFormatado": "123.456.789-00",
    "role": "Cliente"
  }
}
```

**Backend automaticamente:**
- ✅ Consulta ViaCEP e recebe: Avenida Paulista, Bela Vista, São Paulo, SP
- ✅ IGNORA qualquer dados manuais enviados
- ✅ Usa dados do ViaCEP
- ✅ Cria cliente com endereço completo

---

### Exemplo 2: CEP Incompleto + Dados Manuais ✅

**Cenário:** CEP 17200000 (Iguape - só tem cidade) + dados manuais

```json
POST /api/clientes/completar-perfil
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "nomeCompleto": "Maria Santos",
  "cpf": "98765432100",
  "cep": "17200000",
  "numeroEndereco": "50",
  "logradouro": "Rua das Flores",        // ✅ Preenchido manualmente
  "bairro": "Centro",                    // ✅ Preenchido manualmente
  "localidade": "Iguape",                // ✅ Preenchido manualmente
  "uf": "SP"                             // ✅ Preenchido manualmente
}
```

**Resposta (200 OK):**
```json
{
  "mensagem": "Perfil completado com sucesso!",
  "dados": {
    "id": "770e8500-f39c-51e5-b826-556755551111",
    "nomeCompleto": "Maria Santos",
    "email": "maria@example.com",
    "cpfFormatado": "987.654.321-00",
    "role": "Cliente"
  }
}
```

**Backend automaticamente:**
- ✅ Consulta ViaCEP: Recebe só cidade (17200000 = Iguape, SP, sem rua/bairro)
- ✅ Detecta: `PrecisaDadosManual = true` (logradouro vazio)
- ✅ Valida: TODOS os campos manuais foram preenchidos? SIM ✅
- ✅ ACEITA requisição
- ✅ Cria cliente com dados manuais fornecidos

---

### Exemplo 3: CEP Incompleto + Dados Manuais FALTANDO ❌

**Cenário:** CEP 17200000 (Iguape) mas SEM dados manuais (FAST-FAIL)

```json
POST /api/clientes/completar-perfil
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "nomeCompleto": "Carlos Costa",
  "cpf": "55555555500",
  "cep": "17200000",
  "numeroEndereco": "75"
  // ❌ Faltam: logradouro, bairro, localidade, uf
}
```

**Resposta (400 Bad Request):**
```json
{
  "erro": "CEP incompleto ou não encontrado. Informe obrigatoriamente: rua, bairro, cidade e UF."
}
```

**Backend detectou:**
- ✅ CEP 17200000 é incompleto (sem logradouro)
- ✅ FAST-FAIL: Frontend precisa enviar dados manuais
- ✅ Campos manuais estão vazios?
- ❌ SIM! Logradouro: null, Bairro: null, Localidade: null, Uf: null
- ❌ REJEITA com 400 Bad Request (fail-fast)

---

### Exemplo 4: CEP Inválido ❌

**Cenário:** CEP com formato inválido (7 dígitos)

```json
POST /api/clientes/completar-perfil
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "nomeCompleto": "Pedro Silva",
  "cpf": "11111111100",
  "cep": "1720000",        // ❌ 7 dígitos (falta 1)
  "numeroEndereco": "100"
}
```

**Resposta (400 Bad Request):**
```json
{
  "erro": "CEP deve conter exatos 8 dígitos numéricos. Exemplo: 01310100"
}
```

---

### Exemplo 5: CPF Já Cadastrado ❌

**Cenário:** CPF já existe no sistema

```json
POST /api/clientes/completar-perfil
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json

{
  "nomeCompleto": "Ana Silva",
  "cpf": "12345678900",        // ❌ CPF já registrado
  "cep": "01310100",
  "numeroEndereco": "100"
}
```

**Resposta (409 Conflict):**
```json
{
  "erro": "Este CPF já está cadastrado em nossa base."
}
```

---

## 📊 Tabela de Respostas Possíveis

| Cenário | Status | Mensagem |
|---------|--------|----------|
| ✅ CEP completo + dados válidos | 200 OK | Perfil completado com sucesso! |
| ✅ CEP incompleto + dados manuais completos | 200 OK | Perfil completado com sucesso! |
| ❌ CEP inválido (não 8 dígitos) | 400 Bad Request | CEP deve conter exatos 8 dígitos... |
| ❌ CEP incompleto + dados manuais faltando | 400 Bad Request | CEP incompleto... Informe: rua, bairro, cidade, UF |
| ❌ CPF inválido | 400 Bad Request | Erro de domínio (CPF inválido) |
| ❌ CPF já cadastrado | 409 Conflict | Este CPF já está cadastrado... |
| ❌ Email inválido | 400 Bad Request | E-mail com formato inválido |
| ❌ Sem autenticação | 401 Unauthorized | Requires authentication |

---

## 🧪 Fluxos Completos de Teste

### Teste 1: Cadastro com CEP Completo (Happy Path)

```bash
# 1. Registrar conta
POST /api/auth/registrar
{
  "email": "joao@test.com",
  "senha": "Senha@123"
}
→ Retorna: accessToken, refreshToken

# 2. Validar CEP
POST /api/clientes/validar-cep
Authorization: Bearer <token>
{
  "cep": "01310100"
}
→ Retorna: precisaDadosManual=false

# 3. Completar Perfil (sem dados manuais)
POST /api/clientes/completar-perfil
Authorization: Bearer <token>
{
  "nomeCompleto": "João Silva",
  "cpf": "12345678900",
  "cep": "01310100",
  "numeroEndereco": "100"
}
→ 200 OK: Cliente criado
```

---

### Teste 2: Cadastro com CEP Incompleto + Dados Manuais

```bash
# 1. Registrar conta
POST /api/auth/registrar
{
  "email": "maria@test.com",
  "senha": "Senha@123"
}
→ Retorna: accessToken, refreshToken

# 2. Validar CEP
POST /api/clientes/validar-cep
Authorization: Bearer <token>
{
  "cep": "17200000"
}
→ Retorna: precisaDadosManual=true

# 3. Completar Perfil (com dados manuais)
POST /api/clientes/completar-perfil
Authorization: Bearer <token>
{
  "nomeCompleto": "Maria Santos",
  "cpf": "98765432100",
  "cep": "17200000",
  "numeroEndereco": "50",
  "logradouro": "Rua das Flores",
  "bairro": "Centro",
  "localidade": "Iguape",
  "uf": "SP"
}
→ 200 OK: Cliente criado
```

---

### Teste 3: Fast-Fail (CEP incompleto + dados manuais faltando)

```bash
# 1. Registrar conta
POST /api/auth/registrar
{
  "email": "carlos@test.com",
  "senha": "Senha@123"
}
→ Retorna: accessToken, refreshToken

# 2. Validar CEP
POST /api/clientes/validar-cep
{
  "cep": "17200000"
}
→ Retorna: precisaDadosManual=true

# 3. Tentar completar perfil SEM dados manuais
POST /api/clientes/completar-perfil
Authorization: Bearer <token>
{
  "nomeCompleto": "Carlos Costa",
  "cpf": "55555555500",
  "cep": "17200000",
  "numeroEndereco": "75"
  // ❌ Sem dados manuais
}
→ 400 Bad Request: "CEP incompleto... Informe: rua, bairro, cidade e UF"
```

---

## 🔐 Segurança

### Fast-Fail Validation
- ✅ **Validação ANTES de chamar service/database**
- ✅ **Rejeita requisições inválidas na API layer**
- ✅ Economiza I/O e database calls

### Nunca Confie no Frontend
- ✅ **CEP nunca é confiável** - sempre valida (8 dígitos)
- ✅ **Dados manuais podem ser injetados** - sempre valida completude
- ✅ **IdentityId é extraído do Token JWT** - nunca do JSON da requisição

### Tratamento de Exceções
- ✅ **DomainException** → 400 Bad Request (erro de negócio)
- ✅ **ArgumentException** → 400 Bad Request (argumento inválido)
- ✅ **DbUpdateException** → 409 Conflict (duplicata ou restrição)
- ✅ **Exception genérica** → 500 Internal Server Error (erro inesperado)

---

## 📝 Resumo Técnico

| Aspecto | Detalhes |
|--------|----------|
| **Linguagem** | C# 14.0 |
| **.NET** | .NET 10 |
| **Pattern** | Clean Architecture (API → Application → Domain → Infrastructure) |
| **API** | ASP.NET Core 10 |
| **Autenticação** | JWT (Bearer Token) |
| **Banco de Dados** | Entity Framework Core 10 |
| **Serviço Externo** | ViaCEP API (timeout 5s) |
| **Validação** | Fast-Fail (Controller layer) |

---

## ✅ Checklist de Implementação

- ✅ PASSO 16: Validar CEP
  - ✅ Valida 8 dígitos numéricos
  - ✅ Remove formatação (hífens, espaços)
  - ✅ Consulta ViaCEP com timeout 5s
  - ✅ Retorna flag `PrecisaDadosManual`
  - ✅ Sempre retorna 200 OK (fallback para dados manuais)

- ✅ PASSO 17: Completar Perfil com Fast-Fail
  - ✅ Valida CEP (8 dígitos)
  - ✅ Consulta ViaCEP internamente
  - ✅ Se `PrecisaDadosManual=true`: exige Logradouro, Bairro, Localidade, Uf
  - ✅ Se `PrecisaDadosManual=false`: usa ViaCEP, ignora dados manuais
  - ✅ Mescla dados automaticamente
  - ✅ Cria cliente com dados completos
  - ✅ Trata exceções corretamente

---

**Documentação Finalizada** ✅
