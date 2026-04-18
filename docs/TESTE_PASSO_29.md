# Roteiro de Testes - PASSO 29: Catálogo de Endereços

## Pré-requisitos
- ✅ API rodando em `https://localhost:7000`
- ✅ Token JWT válido do usuário logado
- ✅ Cliente já registrado com ID: `f60812f9-ad4f-47e5-ba54-99fffba6d1ee` (substitua pelo seu)

## Teste 1: Criar Endereço com CEP Automático ✅

**URL:** `POST https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos`

**Headers:**
```
Authorization: Bearer [SEU_TOKEN_JWT]
Content-Type: application/json
```

**Body:**
```json
{
  "tipo": 0,
  "cep": "01310-100",
  "numero": "1000",
  "complemento": "Apto 101",
  "ehPrincipal": true
}
```

**Esperado:** 
- Status: `201 Created`
- Response contém: `logradouro`, `bairro`, `cidade`, `estado` preenchidos automaticamente
- CEP normalizado: `01310100`

---

## Teste 2: CEP Não Encontrado + Dados Manuais ✅

**URL:** `POST https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos`

**Body:**
```json
{
  "tipo": 1,
  "cep": "88888-888",
  "logradouro": "Rua Fictícia",
  "bairro": "Bairro Manual",
  "cidade": "Cidade Manual",
  "estado": "XX",
  "numero": "999"
}
```

**Esperado:**
- Status: `201 Created`
- Dados manuais preservados como enviados

---

## Teste 3: CEP Não Encontrado SEM Dados Manuais ❌

**URL:** `POST https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos`

**Body:**
```json
{
  "tipo": 2,
  "cep": "99999-999",
  "numero": "500"
}
```

**Esperado:**
- Status: `400 Bad Request`
- Erro: `CEP_NOT_FOUND_MANUAL_REQUIRED`
- Mensagem: "CEP não encontrado no ViaCEP..."

---

## Teste 4: Listar Todos os Endereços ✅

**URL:** `GET https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos`

**Esperado:**
- Status: `200 OK`
- Lista com todos os endereços criados
- Principal aparece primeiro

---

## Teste 5: Listar com Filtro por Tipo ✅

**URL:** `GET https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos?tipo=0`

**Esperado:**
- Status: `200 OK`
- Apenas endereços com tipo 0 (Residencial)

---

## Teste 6: Obter Endereço Específico ✅

**URL:** `GET https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos/[ENDERECO_ID]`

Copie um `id` da resposta do Teste 4 e substitua em `[ENDERECO_ID]`

**Esperado:**
- Status: `200 OK`
- Dados completos do endereço

---

## Teste 7: Atualizar Endereço com CEP Diferente ✅

**URL:** `PUT https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos/[ENDERECO_ID]`

**Body:**
```json
{
  "tipo": 0,
  "cep": "20040-021",
  "numero": "200",
  "ehPrincipal": false
}
```

**Esperado:**
- Status: `200 OK`
- CEP, logradouro, bairro, cidade, estado atualizados
- Novo CEP normalizado: `20040021`

---

## Teste 8: Deletar Endereço (Soft Delete) ✅

**URL:** `DELETE https://localhost:7000/api/clientes/f60812f9-ad4f-47e5-ba54-99fffba6d1ee/enderecos/[ENDERECO_ID]`

**Esperado:**
- Status: `204 No Content`
- Body: vazio

**Verificação:**
- Faça GET no Teste 4 novamente
- Endereço deletado não deve aparecer

---

## Teste 9: Validações ❌

### 9.1 CEP Formato Inválido
**Body:**
```json
{
  "tipo": 0,
  "cep": "INVALIDO",
  "numero": "100"
}
```
**Esperado:** `400 Bad Request` → `INVALID_CEP_FORMAT`

### 9.2 Número Faltando
**Body:**
```json
{
  "tipo": 0,
  "cep": "01310-100"
}
```
**Esperado:** `400 Bad Request` → `NUMERO_REQUIRED`

### 9.3 ClienteId Inválido
**URL:** `GET https://localhost:7000/api/clientes/00000000-0000-0000-0000-000000000000/enderecos`

**Esperado:** `400 Bad Request` → `INVALID_CLIENT_ID_FORMAT`

---

## Checklist de Validação

- [ ] Teste 1: CEP automático funciona
- [ ] Teste 2: Fallback manual funciona
- [ ] Teste 3: Erro quando CEP não encontrado sem manual
- [ ] Teste 4: Lista todos os endereços
- [ ] Teste 5: Filtro por tipo funciona
- [ ] Teste 6: Obtém endereço específico
- [ ] Teste 7: Atualiza com CEP automático
- [ ] Teste 8: Soft delete funciona (endereço some da lista)
- [ ] Teste 9.1: Validação de CEP formato
- [ ] Teste 9.2: Validação de número obrigatório
- [ ] Teste 9.3: Validação de ClienteId

---

## Dados de Teste (CEP Válidos Brasileiros)

| CEP | Cidade | Rua | UF |
|-----|--------|-----|-----|
| 01310-100 | São Paulo | Avenida Paulista | SP |
| 20040-021 | Rio de Janeiro | Rua Ouvidor | RJ |
| 30140-071 | Belo Horizonte | Avenida Afonso Pena | MG |
| 70040-902 | Brasília | Esplanada dos Ministérios | DF |
| 50010-020 | Recife | Avenida Conde da Boa Vista | PE |

---

## Status Esperado ao Completar

✅ **Todos os 11 testes passando**
✅ **Sem erros de compilação**
✅ **CEP automático funcionando**
✅ **Fallback manual funcionando**
✅ **Soft delete preservando dados**
