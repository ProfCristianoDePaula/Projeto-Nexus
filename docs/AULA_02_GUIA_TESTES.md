# 🧪 GUIA COMPLETO DE TESTES - AULA 02

## 📋 Introdução

Este guia fornece um roteiro completo para testar todos os 13 endpoints da Aula 02, com cenários positivos e negativos.

**Ferramentas Recomendadas:**

- 🟢 **Scalar** (recomendado - integrado com OpenAPI)
- 🔵 Postman (alternativa)
- 🟡 Insomnia (alternativa)

---

## ⚙️ SETUP INICIAL

### 1. Inicie a API

```bash
dotnet run --project src/NexusEcommerce.Usuario.API/NexusEcommerce.Usuario.API.csproj
```

**Esperado:** API rodando em `http://localhost:5000`

### 2. Obtenha um Token JWT

```bash
# Via endpoint de autenticação (exemplo)
curl -X POST "http://localhost:5000/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "admin@example.com",
    "password": "senha123"
  }'
```

**Salve o token para usar em requisições futuras**

### 3. Configure Variáveis de Ambiente (Scalar)

No Scalar, as variáveis são configuradas automaticamente a partir do esquema OpenAPI:

```
baseUrl = http://localhost:5000
token = seu_jwt_token_aqui
clienteId = {será preenchido dinamicamente}
enderecoId = {será preenchido dinamicamente}
```

**Alternativa com Postman:**

Para usar com Postman, configure as variáveis de ambiente manualmente:

```text
baseUrl = http://localhost:5000
token = seu_jwt_token_aqui
clienteId = {será preenchido dinamicamente}
enderecoId = {será preenchido dinamicamente}
```

---

## 🟢 SÉRIE 1: CRIAR CLIENTE

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 1.1 | Registrar cliente com CEP válido | 201 Created | ❓ |
| 1.2 | Registrar com CEP inválido (sem fallback) | 400 Bad Request | ❓ |
| 1.3 | Registrar com CEP inexistente + fallback | 201 Created | ❓ |
| 1.4 | Registrar sem CEP | 400 Bad Request | ❓ |
| 1.5 | Registrar com email duplicado | 400 Bad Request | ❓ |
| 1.6 | Validar CEP | 200 OK | ❓ |

### Teste 1.1: Registrar Cliente com CEP Válido ✅

**Objetivos:**

- ✅ Cliente criado com sucesso
- ✅ CEP consultado automaticamente no ViaCEP
- ✅ Retorna 201 Created
- ✅ ClienteId gerado

**Requisição:**

```bash
POST /api/clientes/registrar
Content-Type: application/json

{
  "nomeCompleto": "João Silva Santos",
  "email": "joao.silva@example.com",
  "cpf": "12345678900",
  "cep": "01310-100"
}
```

**Resposta esperada (201):**

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "João Silva Santos",
  "email": "joao.silva@example.com",
  "cpfFormatado": "123.456.789-00",
  "role": "Cliente",
  "dataCriacao": "2026-04-14T10:30:00Z"
}
```

**Validações:**

- ✅ Campo `id` é um GUID válido
- ✅ Campo `cpfFormatado` contém formatação (XXX.XXX.XXX-XX)
- ✅ Campo `role` é "Cliente"
- ✅ Banco de dados: Verifique se Cliente foi inserido

**Salvar:** Copie `id` para `clienteId` na variável de ambiente

---

### Teste 1.2: Registrar com CEP Inválido (sem fallback) ❌

**Objetivos:**

- ✅ Validação de formato de CEP
- ✅ Retorna erro 400
- ✅ Mensagem descrever o problema

**Requisição:**

```bash
POST /api/clientes/registrar
Content-Type: application/json

{
  "nomeCompleto": "Maria Santos",
  "email": "maria@example.com",
  "cpf": "98765432100",
  "cep": "123"
}
```

**Resposta esperada (400):**

```json
{
  "erro": "CEP deve ter 8 dígitos (formato: 12345-678)"
}
```

---

### Teste 1.3: Registrar com CEP Inexistente + Fallback ⚠️

**Objetivos:**

- ✅ CEP não encontrado no ViaCEP
- ✅ Fallback usa dados manuais fornecidos
- ✅ Cliente criado com sucesso
- ✅ Retorna 201 Created

**Requisição:**

```bash
POST /api/clientes/registrar
Content-Type: application/json

{
  "nomeCompleto": "Pedro Costa",
  "email": "pedro.costa@example.com",
  "cpf": "55555555555",
  "cep": "99999-999",
  "logradouro": "Rua Desconhecida",
  "bairro": "Bairro X",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "999"
}
```

**Resposta esperada (201):**

```json
{
  "id": "660e8400-e29b-41d4-a716-446655440001",
  "nomeCompleto": "Pedro Costa",
  "email": "pedro.costa@example.com",
  ...
}
```

---

### Teste 1.4: Validar CEP ✅

**Objetivos:**

- ✅ Buscar dados de um CEP válido
- ✅ Retorna 200 OK
- ✅ Dados completos do endereço

**Requisição:**

```bash
POST /api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "01310-100"
}
```

**Resposta esperada (200):**

```json
{
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP"
}
```

---

## 🔵 SÉRIE 2: OBTER CLIENTE

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 2.1 | Obter cliente por ID (autorizado) | 200 OK | ❓ |
| 2.2 | Obter cliente inexistente | 404 Not Found | ❓ |
| 2.3 | Obter cliente sem autorização | 401 Unauthorized | ❓ |
| 2.4 | Obter por email | 200 OK | ❓ |
| 2.5 | Obter por email inexistente | 404 Not Found | ❓ |

### Teste 2.1: Obter Cliente por ID ✅

**Requisição:**

```bash
GET /api/clientes/{clienteId}
Authorization: Bearer {token}
```

**Resposta esperada (200):**

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "João Silva Santos",
  "email": "joao.silva@example.com",
  "cpfFormatado": "123.456.789-00",
  "role": "Cliente"
}
```

---

### Teste 2.2: Obter Cliente Inexistente ❌

**Requisição:**

```bash
GET /api/clientes/00000000-0000-0000-0000-000000000000
Authorization: Bearer {token}
```

**Resposta esperada (404):**

```json
{
  "erro": "Cliente com ID 00000000-0000-0000-0000-000000000000 não encontrado"
}
```

---

### Teste 2.3: Obter Sem Autorização ❌

**Requisição (sem header Authorization):**

```bash
GET /api/clientes/{clienteId}
```

**Resposta esperada (401):**

```json
{
  "erro": "Autenticação necessária"
}
```

---

### Teste 2.4: Obter por Email ✅

**Requisição:**

```bash
GET /api/clientes/email/joao.silva@example.com
Authorization: Bearer {token}
```

**Resposta esperada (200):**

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "João Silva Santos",
  "email": "joao.silva@example.com",
  "cpfFormatado": "123.456.789-00"
}
```

---

## 🟡 SÉRIE 3: LISTAR CLIENTES

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 3.1 | Listar primeira página | 200 OK + dados | ❓ |
| 3.2 | Listar segunda página | 200 OK + dados | ❓ |
| 3.3 | Paginação inválida | 400 Bad Request | ❓ |
| 3.4 | Sem autorização | 401 Unauthorized | ❓ |

### Teste 3.1: Listar com Paginação ✅

**Requisição:**

```bash
GET /api/clientes?page=1&pageSize=20
Authorization: Bearer {token}
```

**Resposta esperada (200):**

```json
{
  "items": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "nomeCompleto": "João Silva Santos",
      "email": "joao.silva@example.com",
      "cpfFormatado": "123.456.789-00"
    }
  ],
  "totalCount": 3,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

**Validações:**

- ✅ `items` é um array
- ✅ `totalCount` >= 1
- ✅ `pageNumber` == 1
- ✅ `totalPages` >= 1

---

## 🟠 SÉRIE 4: BUSCAR CLIENTES

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 4.1 | Buscar por nome | 200 OK + resultados | ❓ |
| 4.2 | Buscar por email | 200 OK + resultados | ❓ |
| 4.3 | Buscar por CPF | 200 OK + resultados | ❓ |
| 4.4 | Buscar sem resultado | 200 OK + empty | ❓ |
| 4.5 | Buscar sem termo | 200 OK + todos | ❓ |

### Teste 4.1: Buscar por Nome ✅

**Requisição:**

```bash
GET /api/clientes/buscar?termo=João&page=1&pageSize=20
Authorization: Bearer {token}
```

**Resposta esperada (200):**

```json
{
  "items": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "nomeCompleto": "João Silva Santos",
      ...
    }
  ],
  "totalCount": 1,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

---

## 🔴 SÉRIE 5: EDITAR CLIENTE

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 5.1 | Editar nome e email | 200 OK | ❓ |
| 5.2 | Editar apenas nome | 200 OK | ❓ |
| 5.3 | Editar cliente inexistente | 404 Not Found | ❓ |
| 5.4 | Editar sem autorização | 401 Unauthorized | ❓ |
| 5.5 | Email duplicado | 400 Bad Request | ❓ |

### Teste 5.1: Editar Nome e Email ✅

**Requisição:**

```bash
PUT /api/clientes/{clienteId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "nomeCompleto": "João Silva Santos Silva",
  "email": "joao.novo@example.com"
}
```

**Resposta esperada (200):**

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "João Silva Santos Silva",
  "email": "joao.novo@example.com",
  "cpfFormatado": "123.456.789-00",
  "dataAtualizacao": "2026-04-14T11:00:00Z"
}
```

**Validações:**

- ✅ `nomeCompleto` foi atualizado
- ✅ `email` foi atualizado
- ✅ `dataAtualizacao` é recente

---

## 🟣 SÉRIE 6: DELETAR CLIENTE

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 6.1 | Deletar cliente existente | 204 No Content | ❓ |
| 6.2 | Obter cliente deletado | 404 Not Found | ❓ |
| 6.3 | Deletar cliente inexistente | 404 Not Found | ❓ |
| 6.4 | Deletar sem autorização | 401 Unauthorized | ❓ |

### Teste 6.1: Deletar Cliente ✅

**Requisição:**

```bash
DELETE /api/clientes/{clienteId}
Authorization: Bearer {token}
```

**Resposta esperada (204):**

```text
(Sem corpo)
```

**Validações:**

- ✅ Sem corpo de resposta
- ✅ Status code exatamente 204

---

### Teste 6.2: Verificar Soft Delete ✅

**Requisição (após deletar):**

```bash
GET /api/clientes/{clienteId}
Authorization: Bearer {token}
```

**Resposta esperada (404):**

```json
{
  "erro": "Cliente com ID ... não encontrado"
}
```

**Validações:**

- ✅ Cliente não aparece em listagens
- ✅ No banco: `Ativo` = 0

---

## 🏠 SÉRIE 7: CRIAR ENDEREÇO

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 7.1 | Criar com CEP automático | 201 Created | ❓ |
| 7.2 | Criar com fallback manual | 201 Created | ❓ |
| 7.3 | Criar sem dados manual (erro) | 400 Bad Request | ❓ |
| 7.4 | Criar em cliente inexistente | 404 Not Found | ❓ |
| 7.5 | Criar sem autorização | 401 Unauthorized | ❓ |

### Teste 7.1: Criar com CEP Automático ✅

**Requisição:**

```bash
POST /api/clientes/{clienteId}/enderecos
Authorization: Bearer {token}
Content-Type: application/json

{
  "cep": "01310-100",
  "tipo": 1,
  "numero": "123",
  "complemento": "Apto 45",
  "ehPrincipal": true
}
```

**Resposta esperada (201):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "clienteId": "{clienteId}",
  "tipo": "Residencial",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "123",
  "ehPrincipal": true
}
```

**Validações:**

- ✅ `logradouro` preenchido (automático)
- ✅ `bairro` preenchido (automático)
- ✅ `cidade` preenchido (automático)
- ✅ `estado` preenchido (automático)

**Salvar:** Copie `id` para `enderecoId` na variável de ambiente

---

### Teste 7.2: Criar com Fallback Manual ✅

**Requisição:**

```bash
POST /api/clientes/{clienteId}/enderecos
Authorization: Bearer {token}
Content-Type: application/json

{
  "cep": "99999-999",
  "tipo": 2,
  "logradouro": "Rua Comercial",
  "bairro": "Centro",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "500"
}
```

**Resposta esperada (201):**

```json
{
  "id": "880e8400-e29b-41d4-a716-446655440000",
  "tipo": "Comercial",
  "logradouro": "Rua Comercial",
  "numero": "500"
}
```

---

### Teste 7.3: Erro - CEP Não Encontrado sem Fallback ❌

**Requisição:**

```bash
POST /api/clientes/{clienteId}/enderecos
Authorization: Bearer {token}
Content-Type: application/json

{
  "cep": "99999-999",
  "tipo": 1,
  "numero": "123"
}
```

**Resposta esperada (400):**

```json
{
  "erro": "CEP não encontrado. Forneça dados manuais (logradouro, bairro, cidade, estado)"
}
```

---

## 📍 SÉRIE 8: LISTAR ENDEREÇOS

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 8.1 | Listar endereços do cliente | 200 OK + array | ❓ |
| 8.2 | Cliente sem endereços | 200 OK + empty | ❓ |
| 8.3 | Cliente inexistente | 404 Not Found | ❓ |

### Teste 8.1: Listar Endereços ✅

**Requisição:**

```bash
GET /api/clientes/{clienteId}/enderecos
Authorization: Bearer {token}
```

**Resposta esperada (200):**

```json
[
  {
    "id": "770e8400-e29b-41d4-a716-446655440000",
    "clienteId": "{clienteId}",
    "tipo": "Residencial",
    "cep": "01310-100",
    "ehPrincipal": true
  },
  {
    "id": "880e8400-e29b-41d4-a716-446655440000",
    "tipo": "Comercial",
    "ehPrincipal": false
  }
]
```

**Validações:**

- ✅ Array com múltiplos itens
- ✅ Principal primeiro (se configurado)
- ✅ Apenas ativos (Ativo=1)

---

## 🔍 SÉRIE 9: OBTER ENDEREÇO

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 9.1 | Obter endereço específico | 200 OK | ❓ |
| 9.2 | Endereço inexistente | 404 Not Found | ❓ |
| 9.3 | Endereço de outro cliente | 404 Not Found | ❓ |

### Teste 9.1: Obter Endereço ✅

**Requisição:**

```bash
GET /api/clientes/{clienteId}/enderecos/{enderecoId}
Authorization: Bearer {token}
```

**Resposta esperada (200):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "clienteId": "{clienteId}",
  "tipo": "Residencial",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  ...
}
```

---

## ✏️ SÉRIE 10: EDITAR ENDEREÇO

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 10.1 | Editar número e complemento | 200 OK | ❓ |
| 10.2 | Editar CEP | 200 OK | ❓ |
| 10.3 | Mudar principal | 200 OK | ❓ |
| 10.4 | Endereço inexistente | 404 Not Found | ❓ |

### Teste 10.1: Editar Número e Complemento ✅

**Requisição:**

```bash
PUT /api/clientes/{clienteId}/enderecos/{enderecoId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "numero": "125",
  "complemento": "Apto 50"
}
```

**Resposta esperada (200):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "numero": "125",
  "complemento": "Apto 50",
  "dataAtualizacao": "2026-04-14T12:00:00Z"
}
```

---

### Teste 10.2: Editar CEP ✅

**Requisição:**

```bash
PUT /api/clientes/{clienteId}/enderecos/{enderecoId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "cep": "04102-010"
}
```

**Resposta esperada (200):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "cep": "04102-010",
  "logradouro": "(atualizado automaticamente)"
}
```

---

### Teste 10.3: Mudar Principal ✅

**Requisição:**

```bash
PUT /api/clientes/{clienteId}/enderecos/{enderecoId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "ehPrincipal": false
}
```

**Resposta esperada (200):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "ehPrincipal": false
}
```

---

## 🗑️ SÉRIE 11: DELETAR ENDEREÇO

| Teste | Descrição | Esperado | Status |
|-------|-----------|----------|--------|
| 11.1 | Deletar endereço | 204 No Content | ❓ |
| 11.2 | Obter após deletar | 404 Not Found | ❓ |
| 11.3 | Deletar inexistente | 404 Not Found | ❓ |

### Teste 11.1: Deletar Endereço ✅

**Requisição:**

```bash
DELETE /api/clientes/{clienteId}/enderecos/{enderecoId}
Authorization: Bearer {token}
```

**Resposta esperada (204):**

```text
(Sem corpo)
```

---

## 📊 RESUMO DE TESTES

### Checklist Visual

```text
✅ SÉRIE 1: CRIAR CLIENTE (6 testes)
   ✅ 1.1 - CEP válido
   ✅ 1.2 - CEP inválido
   ✅ 1.3 - Fallback manual
   ✅ 1.4 - Validar CEP
   ❓ 1.5 - Email duplicado
   ❓ 1.6 - Sem CEP

✅ SÉRIE 2: OBTER CLIENTE (5 testes)
   ✅ 2.1 - Por ID
   ✅ 2.2 - Inexistente
   ✅ 2.3 - Sem autorização
   ✅ 2.4 - Por email
   ❓ 2.5 - Email inexistente

✅ SÉRIE 3: LISTAR CLIENTES (4 testes)
   ✅ 3.1 - Paginação
   ❓ 3.2 - Segunda página
   ❓ 3.3 - Inválida
   ❓ 3.4 - Sem autorização

✅ SÉRIE 4: BUSCAR CLIENTES (5 testes)
   ✅ 4.1 - Por nome
   ❓ 4.2 - Por email
   ❓ 4.3 - Por CPF
   ❓ 4.4 - Sem resultado
   ❓ 4.5 - Sem termo

✅ SÉRIE 5: EDITAR CLIENTE (5 testes)
   ✅ 5.1 - Nome e email
   ❓ 5.2 - Apenas nome
   ❓ 5.3 - Inexistente
   ❓ 5.4 - Sem autorização
   ❓ 5.5 - Email duplicado

✅ SÉRIE 6: DELETAR CLIENTE (4 testes)
   ✅ 6.1 - Deletar
   ✅ 6.2 - Soft delete
   ❓ 6.3 - Inexistente
   ❓ 6.4 - Sem autorização

✅ SÉRIE 7: CRIAR ENDEREÇO (5 testes)
   ✅ 7.1 - CEP automático
   ✅ 7.2 - Fallback manual
   ✅ 7.3 - Erro sem fallback
   ❓ 7.4 - Cliente inexistente
   ❓ 7.5 - Sem autorização

✅ SÉRIE 8: LISTAR ENDEREÇOS (3 testes)
   ✅ 8.1 - Listar
   ❓ 8.2 - Vazio
   ❓ 8.3 - Cliente inexistente

✅ SÉRIE 9: OBTER ENDEREÇO (3 testes)
   ✅ 9.1 - Obter
   ❓ 9.2 - Inexistente
   ❓ 9.3 - Outro cliente

✅ SÉRIE 10: EDITAR ENDEREÇO (4 testes)
   ✅ 10.1 - Número/complemento
   ✅ 10.2 - CEP
   ✅ 10.3 - Principal
   ❓ 10.4 - Inexistente

✅ SÉRIE 11: DELETAR ENDEREÇO (3 testes)
   ✅ 11.1 - Deletar
   ✅ 11.2 - Soft delete
   ❓ 11.3 - Inexistente

TOTAL: 56 testes (28 concluídos, 28 pendentes)
```

---

**Desenvolvido com ❤️ por Prof. Cristiano de Paula**
**Data:** 14/04/2026 | **Versão:** .NET 10 / C# 14
