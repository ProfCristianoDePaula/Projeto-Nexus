# 🚀 EXEMPLOS cURL - AULA 02

## 📌 Como Usar Este Guia

1. **Substitua os valores:**
   - `{baseUrl}` → `http://localhost:5000`
   - `{token}` → Seu JWT token
   - `{clienteId}` → ID de um cliente existente
   - `{enderecoId}` → ID de um endereço existente

2. **Execute no terminal:**
   ```bash
   curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
     -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..."
   ```

3. **Instale ferramentas:**
   - **Windows:** Use PowerShell ou [Git Bash](https://git-scm.com/)
   - **Linux/Mac:** `curl` nativo
   - **Visual Studio:** Use o recurso "Generate HTTP Request" nas requisições

---

## 🟢 BLOCO 1: CRIAR CLIENTE

### 1.1 Registrar Novo Cliente (CEP Automático)

```bash
curl -X POST "http://localhost:5000/api/clientes/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "João Silva Santos",
    "email": "joao.silva@example.com",
    "cpf": "12345678900",
    "cep": "01310-100"
  }'
```

**Resposta esperada (201 Created):**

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

---

### 1.2 Registrar com CEP Não Encontrado (Fallback Manual)

```bash
curl -X POST "http://localhost:5000/api/clientes/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "Maria Santos",
    "email": "maria@example.com",
    "cpf": "98765432100",
    "cep": "99999-999",
    "logradouro": "Rua Desconhecida",
    "bairro": "Meu Bairro",
    "cidade": "Minha Cidade",
    "estado": "SP",
    "numero": "999"
  }'
```

**Resposta esperada (201 Created):**

```json
{
  "id": "660e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "Maria Santos",
  "email": "maria@example.com",
  "cpfFormatado": "987.654.321-00",
  "role": "Cliente"
}
```

---

### 1.3 Validar CEP

```bash
curl -X POST "http://localhost:5000/api/clientes/validar-cep" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "01310-100"
  }'
```

**Resposta esperada (200 OK):**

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

## 🔵 BLOCO 2: OBTER CLIENTE

### 2.1 Obter Cliente por ID

```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (200 OK):**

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

---

### 2.2 Obter Cliente por Email

```bash
curl -X GET "http://localhost:5000/api/clientes/email/joao.silva@example.com" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (200 OK):**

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

### 2.3 Obter Cliente Inexistente

```bash
curl -X GET "http://localhost:5000/api/clientes/00000000-0000-0000-0000-000000000000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (404 Not Found):**

```json
{
  "erro": "Cliente com ID 00000000-0000-0000-0000-000000000000 não encontrado"
}
```

---

## 🟡 BLOCO 3: LISTAR CLIENTES

### 3.1 Listar com Paginação (Padrão: página 1, 20 itens)

```bash
curl -X GET "http://localhost:5000/api/clientes?page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (200 OK):**

```json
{
  "items": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "nomeCompleto": "João Silva Santos",
      "email": "joao.silva@example.com",
      "cpfFormatado": "123.456.789-00",
      "dataCriacao": "2026-04-14T10:30:00Z"
    },
    {
      "id": "660e8400-e29b-41d4-a716-446655440001",
      "nomeCompleto": "Maria Santos",
      "email": "maria@example.com",
      "cpfFormatado": "987.654.321-00",
      "dataCriacao": "2026-04-14T10:45:00Z"
    }
  ],
  "totalCount": 2,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

---

### 3.2 Listar Segunda Página (10 itens por página)

```bash
curl -X GET "http://localhost:5000/api/clientes?page=2&pageSize=10" \
  -H "Authorization: Bearer {token}"
```

---

## 🔴 BLOCO 4: BUSCAR CLIENTES

### 4.1 Buscar por Nome

```bash
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=João&page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (200 OK):**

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
  "totalCount": 1,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

---

### 4.2 Buscar por Email

```bash
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=silva@example.com&page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

---

### 4.3 Buscar por CPF

```bash
curl -X GET "http://localhost:5000/api/clientes/buscar?termo=123.456.789-00&page=1&pageSize=20" \
  -H "Authorization: Bearer {token}"
```

---

## 🟠 BLOCO 5: EDITAR CLIENTE

### 5.1 Editar Nome e Email

```bash
curl -X PUT "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "João Silva Santos Silva",
    "email": "joao.novo@example.com"
  }'
```

**Resposta esperada (200 OK):**

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "nomeCompleto": "João Silva Santos Silva",
  "email": "joao.novo@example.com",
  "cpfFormatado": "123.456.789-00",
  "role": "Cliente",
  "dataAtualizacao": "2026-04-14T11:00:00Z"
}
```

---

### 5.2 Apenas Editar Nome

```bash
curl -X PUT "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "João Silva Novo"
  }'
```

---

## 🔥 BLOCO 6: DELETAR CLIENTE

### 6.1 Deletar Cliente (Soft Delete)

```bash
curl -X DELETE "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (204 No Content):**

```text
(Sem corpo)
```

---

### 6.2 Tentar Obter Cliente Deletado

```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (404 Not Found):**

```json
{
  "erro": "Cliente com ID 550e8400-e29b-41d4-a716-446655440000 não encontrado"
}
```

---

## 🏠 BLOCO 7: CRIAR ENDEREÇO

### 7.1 Criar Endereço com CEP Automático

```bash
curl -X POST "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "01310-100",
    "tipo": 1,
    "numero": "123",
    "complemento": "Apto 45",
    "ehPrincipal": true
  }'
```

**Resposta esperada (201 Created):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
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
  "dataCriacao": "2026-04-14T10:35:00Z"
}
```

---

### 7.2 Criar Endereço Comercial com Fallback Manual

```bash
curl -X POST "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "99999-999",
    "tipo": 2,
    "logradouro": "Rua Comercial",
    "bairro": "Centro",
    "cidade": "São Paulo",
    "estado": "SP",
    "numero": "500",
    "ehPrincipal": false
  }'
```

**Resposta esperada (201 Created):**

```json
{
  "id": "880e8400-e29b-41d4-a716-446655440000",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "tipo": "Comercial",
  "cep": "99999-999",
  "logradouro": "Rua Comercial",
  "numero": "500"
}
```

---

### 7.3 Criar Endereço sem Dados (Erro)

```bash
curl -X POST "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "99999-999",
    "tipo": 1,
    "numero": "123"
  }'
```

**Resposta esperada (400 Bad Request):**

```json
{
  "erro": "CEP não encontrado. Forneça dados manuais (logradouro, bairro, cidade, estado)"
}
```

---

## 📍 BLOCO 8: LISTAR ENDEREÇOS

### 8.1 Listar Todos os Endereços do Cliente

```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (200 OK):**

```json
[
  {
    "id": "770e8400-e29b-41d4-a716-446655440000",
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
    "dataCriacao": "2026-04-14T10:35:00Z"
  },
  {
    "id": "880e8400-e29b-41d4-a716-446655440000",
    "clienteId": "550e8400-e29b-41d4-a716-446655440000",
    "tipo": "Comercial",
    "cep": "99999-999",
    "logradouro": "Rua Comercial",
    "numero": "500",
    "ehPrincipal": false
  }
]
```

---

## 🔍 BLOCO 9: OBTER ENDEREÇO

### 9.1 Obter Endereço Específico

```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/770e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (200 OK):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "tipo": "Residencial",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "123",
  "complemento": "Apto 45",
  "ehPrincipal": true
}
```

---

## ✏️ BLOCO 10: EDITAR ENDEREÇO

### 10.1 Editar Endereço (Manter CEP Atual)

```bash
curl -X PUT "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/770e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "numero": "125",
    "complemento": "Apto 50"
  }'
```

**Resposta esperada (200 OK):**

```json
{
  "id": "770e8400-e29b-41d4-a716-446655440000",
  "clienteId": "550e8400-e29b-41d4-a716-446655440000",
  "tipo": "Residencial",
  "cep": "01310-100",
  "logradouro": "Avenida Paulista",
  "numero": "125",
  "complemento": "Apto 50",
  "ehPrincipal": true,
  "dataAtualizacao": "2026-04-14T11:15:00Z"
}
```

---

### 10.2 Editar e Mudar CEP

```bash
curl -X PUT "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/770e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "04102-010",
    "numero": "200"
  }'
```

---

### 10.3 Mudar Endereço Principal

```bash
curl -X PUT "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/770e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "ehPrincipal": false
  }'
```

---

## 🗑️ BLOCO 11: DELETAR ENDEREÇO

### 11.1 Deletar Endereço (Soft Delete)

```bash
curl -X DELETE "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/770e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (204 No Content):**

```text
(Sem corpo)
```

---

### 11.2 Tentar Obter Endereço Deletado

```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000/enderecos/770e8400-e29b-41d4-a716-446655440000" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (404 Not Found):**

```json
{
  "erro": "Endereço não encontrado"
}
```

---

## ⚠️ BLOCO 12: TRATAMENTO DE ERROS

### 12.1 Cliente Não Autorizado

```bash
curl -X GET "http://localhost:5000/api/clientes/550e8400-e29b-41d4-a716-446655440000"
```

**Resposta esperada (401 Unauthorized):**

```json
{
  "erro": "Autenticação necessária"
}
```

---

### 12.2 Cliente ID Inválido

```bash
curl -X GET "http://localhost:5000/api/clientes/invalido" \
  -H "Authorization: Bearer {token}"
```

**Resposta esperada (400 Bad Request):**

```json
{
  "erro": "ClienteId inválido"
}
```

---

### 12.3 CEP Inválido

```bash
curl -X POST "http://localhost:5000/api/clientes/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "Teste",
    "email": "teste@example.com",
    "cpf": "12345678900",
    "cep": "123"
  }'
```

**Resposta esperada (400 Bad Request):**

```json
{
  "erro": "CEP deve ter 8 dígitos (formato: 12345-678)"
}
```

---

## 🛠️ DICAS DE TROUBLESHOOTING

### Erro: "No 'Access-Control-Allow-Origin' header"

**Solução:** Configure CORS no `Program.cs`

### Erro: "Token Inválido"

**Solução:** Use um token válido ou remova a autenticação temporariamente

### Erro: "Connection Refused"

**Solução:** Certifique-se que a API está rodando em `http://localhost:5000`

### Erro: "CEP não encontrado"

**Solução:** Verifique o CEP em <https://viacep.com.br/> ou forneça dados manuais

---

## 💾 SALVAR COMO SCRIPT

Você pode salvar esses comandos em um arquivo `.sh` para reutilizar:

**arquivo: test-api.sh**

```bash
#!/bin/bash

# Variáveis
BASE_URL="http://localhost:5000"
TOKEN="seu_token_aqui"
CLIENT_ID="550e8400-e29b-41d4-a716-446655440000"

# Teste 1: Criar Cliente
echo "Criando cliente..."
curl -X POST "$BASE_URL/api/clientes/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "nomeCompleto": "Teste",
    "email": "teste@example.com",
    "cpf": "12345678900",
    "cep": "01310-100"
  }'

echo ""
echo "Teste concluído!"
```

**Executar:**

```bash
chmod +x test-api.sh
./test-api.sh
```

---

## 🔗 Ferramentas Recomendadas

- **Postman** - Interface gráfica para requisições
- **Insomnia** - Similar ao Postman, mais leve
- **ThunderClient** - Extensão do VS Code
- **REST Client** - Extensão do VS Code (arquivo `.http`)

---

**Desenvolvido com ❤️ por Prof. Cristiano de Paula**
**Data:** 14/04/2026 | **Versão:** .NET 10 / C# 14
