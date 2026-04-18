# 🧪 Guia Completo de Testes - Postman/Insomnia

## 📋 Configuração Inicial

### 1. Variáveis de Ambiente (Postman)

Criar um novo environment chamado `NexusEcommerce-Local`:

```json
{
  "name": "NexusEcommerce-Local",
  "values": [
    {
      "key": "base_url",
      "value": "http://localhost:5000",
      "enabled": true
    },
    {
      "key": "email",
      "value": "teste@example.com",
      "enabled": true
    },
    {
      "key": "senha",
      "value": "Senha@123",
      "enabled": true
    },
    {
      "key": "access_token",
      "value": "",
      "enabled": true
    },
    {
      "key": "refresh_token",
      "value": "",
      "enabled": true
    },
    {
      "key": "cpf",
      "value": "12345678900",
      "enabled": true
    }
  ]
}
```

---

## 🔐 ETAPA 0: Autenticação

### 1.1 Registrar Nova Conta

**Descrição:** Criar nova conta de usuário antes de validar CEP

**Request:**
```
POST {{base_url}}/api/auth/registrar
Content-Type: application/json

{
  "email": "{{email}}",
  "senha": "{{senha}}"
}
```

**Teste (Postman - Tab Tests):**
```javascript
if (pm.response.code === 200) {
    var jsonData = pm.response.json();
    pm.environment.set("access_token", jsonData.accessToken);
    pm.environment.set("refresh_token", jsonData.refreshToken);
    pm.test("✅ Token salvo com sucesso", function() {
        pm.expect(jsonData.accessToken).to.be.a('string');
    });
}
```

**Respostas:**
- ✅ 200 OK
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "550e8400-e29b-41d4-a716-446655440000",
  "expiresIn": 3600
}
```

- ❌ 400 Bad Request (email inválido)
```json
{
  "errors": {
    "Email": ["'email@' is not a valid email address"]
  }
}
```

- ❌ 400 Bad Request (senha fraca)
```json
{
  "errors": {
    "Senha": ["Passwords must have at least one lowercase"]
  }
}
```

---

---

## 🔍 ETAPA 1: Validar CEP (PASSO 16)

### 2.1 Validar CEP - Caso 1: CEP Completo

**Descrição:** Validar CEP válido com endereço completo

**Request:**
```
POST {{base_url}}/api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "01310100"
}
```

**Testes:**
```javascript
pm.test("✅ Status 200 OK", function() {
    pm.response.to.have.status(200);
});

pm.test("✅ PrecisaDadosManual = false", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.precisaDadosManual).to.equal(false);
});

pm.test("✅ Logradouro preenchido", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.logradouro).to.be.a('string');
    pm.expect(jsonData.logradouro.length).to.be.greaterThan(0);
});

pm.test("✅ Bairro preenchido", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.bairro).to.be.a('string');
});

pm.test("✅ Cidade preenchida", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.localidade).to.equal("São Paulo");
});

pm.test("✅ UF preenchido", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.uf).to.equal("SP");
});
```

**Resposta Esperada:**
```json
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

---

### 2.2 Validar CEP - Caso 2: CEP Incompleto

**Descrição:** CEP válido mas sem endereço específico (só cidade)

**Request:**
```
POST {{base_url}}/api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "17200000"
}
```

**Testes:**
```javascript
pm.test("✅ Status 200 OK", function() {
    pm.response.to.have.status(200);
});

pm.test("✅ Valido = true", function() {
    pm.response.json().valido === true;
});

pm.test("✅ PrecisaDadosManual = true", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.precisaDadosManual).to.equal(true);
});

pm.test("✅ Logradouro = null (precisa manual)", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.logradouro).to.be.null;
});

pm.test("✅ Bairro = null (precisa manual)", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.bairro).to.be.null;
});

pm.test("✅ Localidade preenchida", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.localidade).to.equal("Iguape");
});
```

**Resposta Esperada:**
```json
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

---

### 2.3 Validar CEP - Caso 3: CEP Não Encontrado

**Descrição:** CEP inválido/não encontrado

**Request:**
```
POST {{base_url}}/api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "00000000"
}
```

**Testes:**
```javascript
pm.test("✅ Status 200 OK (fallback)", function() {
    pm.response.to.have.status(200);
});

pm.test("✅ Valido = false", function() {
    pm.response.json().valido === false;
});

pm.test("✅ PrecisaDadosManual = true", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.precisaDadosManual).to.equal(true);
});

pm.test("✅ Todos campos de endereço vazios", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.logradouro).to.be.null;
    pm.expect(jsonData.bairro).to.be.null;
    pm.expect(jsonData.localidade).to.equal("");
    pm.expect(jsonData.uf).to.equal("");
});
```

**Resposta Esperada:**
```json
{
  "valido": false,
  "cep": "00000000",
  "logradouro": null,
  "bairro": null,
  "localidade": "",
  "uf": "",
  "precisaDadosManual": true,
  "mensagem": "Não foi possível localizar o CEP informado..."
}
```

---

### 2.4 Validar CEP - Caso 4: Formato Inválido

**Descrição:** CEP com menos de 8 dígitos

**Request:**
```
POST {{base_url}}/api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "1720000"
}
```

**Testes:**
```javascript
pm.test("❌ Status 400 Bad Request", function() {
    pm.response.to.have.status(400);
});

pm.test("❌ Mensagem de erro clara", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.erro).to.include("8 dígitos");
});
```

**Resposta Esperada:**
```json
{
  "erro": "CEP deve conter exatos 8 dígitos numéricos. Exemplo: 01310100"
}
```

---

### 2.5 Validar CEP - Caso 5: CEP Vazio

**Descrição:** CEP não informado

**Request:**
```
POST {{base_url}}/api/clientes/validar-cep
Content-Type: application/json

{
  "cep": ""
}
```

**Resposta Esperada:**
```json
{
  "erro": "CEP deve conter exatos 8 dígitos numéricos. Exemplo: 01310100"
}
```

---

### 2.6 Validar CEP - Caso 6: CEP com Formatação

**Descrição:** CEP com hífen (deve ser normalizado)

**Request:**
```
POST {{base_url}}/api/clientes/validar-cep
Content-Type: application/json

{
  "cep": "01310-100"
}
```

**Testes:**
```javascript
pm.test("✅ Aceita CEP com formatação", function() {
    pm.response.to.have.status(200);
});

pm.test("✅ CEP normalizado (sem hífen)", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.cep).to.equal("01310100");
});
```

**Resposta Esperada:**
```json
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

---

---

## ⚡ ETAPA 2: Completar Perfil (PASSO 17)

### 3.1 Completar Perfil - Caso 1: CEP Completo

**Descrição:** CEP válido com endereço automático

**Request:**
```
POST {{base_url}}/api/clientes/completar-perfil
Authorization: Bearer {{access_token}}
Content-Type: application/json

{
  "nomeCompleto": "João Silva Santos",
  "cpf": "{{cpf}}",
  "cep": "01310100",
  "numeroEndereco": "100"
}
```

**Testes:**
```javascript
pm.test("✅ Status 200 OK", function() {
    pm.response.to.have.status(200);
});

pm.test("✅ Mensagem de sucesso", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.mensagem).to.include("sucesso");
});

pm.test("✅ Cliente criado com dados", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.dados.id).to.be.a('string');
    pm.expect(jsonData.dados.nomeCompleto).to.equal("João Silva Santos");
    pm.expect(jsonData.dados.email).to.be.a('string');
    pm.expect(jsonData.dados.role).to.equal("Cliente");
});
```

**Resposta Esperada:**
```json
{
  "mensagem": "Perfil completado com sucesso!",
  "dados": {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "nomeCompleto": "João Silva Santos",
    "email": "teste@example.com",
    "cpfFormatado": "123.456.789-00",
    "role": "Cliente"
  }
}
```

---

### 3.2 Completar Perfil - Caso 2: CEP Incompleto + Dados Manuais

**Descrição:** CEP incompleto com dados manuais preenchidos (ACEITO)

**Request:**
```
POST {{base_url}}/api/clientes/completar-perfil
Authorization: Bearer {{access_token}}
Content-Type: application/json

{
  "nomeCompleto": "Maria Santos Costa",
  "cpf": "98765432100",
  "cep": "17200000",
  "numeroEndereco": "50",
  "logradouro": "Rua das Flores",
  "bairro": "Centro",
  "localidade": "Iguape",
  "uf": "SP"
}
```

**Testes:**
```javascript
pm.test("✅ Status 200 OK", function() {
    pm.response.to.have.status(200);
});

pm.test("✅ Perfil criado com dados manuais", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.dados.id).to.be.a('string');
});
```

**Resposta Esperada:**
```json
{
  "mensagem": "Perfil completado com sucesso!",
  "dados": {
    "id": "660e9500-f39d-51f5-c936-667865662111",
    "nomeCompleto": "Maria Santos Costa",
    "email": "teste@example.com",
    "cpfFormatado": "987.654.321-00",
    "role": "Cliente"
  }
}
```

---

### 3.3 Completar Perfil - Caso 3: CEP Incompleto SEM Dados Manuais (FAST-FAIL)

**Descrição:** CEP incompleto mas dados manuais faltando → REJEITA

**Request:**
```
POST {{base_url}}/api/clientes/completar-perfil
Authorization: Bearer {{access_token}}
Content-Type: application/json

{
  "nomeCompleto": "Carlos Costa",
  "cpf": "55555555500",
  "cep": "17200000",
  "numeroEndereco": "75"
}
```

**Testes:**
```javascript
pm.test("❌ Status 400 Bad Request", function() {
    pm.response.to.have.status(400);
});

pm.test("❌ Erro sobre dados manuais faltando", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.erro).to.include("CEP incompleto");
    pm.expect(jsonData.erro).to.include("rua");
    pm.expect(jsonData.erro).to.include("bairro");
    pm.expect(jsonData.erro).to.include("cidade");
    pm.expect(jsonData.erro).to.include("UF");
});
```

**Resposta Esperada:**
```json
{
  "erro": "CEP incompleto ou não encontrado. Informe obrigatoriamente: rua, bairro, cidade e UF."
}
```

---

### 3.4 Completar Perfil - Caso 4: CEP Inválido (não 8 dígitos)

**Descrição:** CEP com formato incorreto

**Request:**
```
POST {{base_url}}/api/clientes/completar-perfil
Authorization: Bearer {{access_token}}
Content-Type: application/json

{
  "nomeCompleto": "Pedro Silva",
  "cpf": "11111111100",
  "cep": "1720000",
  "numeroEndereco": "100"
}
```

**Resposta Esperada:**
```json
{
  "erro": "CEP deve conter exatos 8 dígitos numéricos. Exemplo: 01310100"
}
```

---

### 3.5 Completar Perfil - Caso 5: CPF Duplicado

**Descrição:** CPF já registrado no sistema

**Pré-requisito:** Já ter criado cliente com este CPF antes

**Request:**
```
POST {{base_url}}/api/clientes/completar-perfil
Authorization: Bearer {{access_token}}
Content-Type: application/json

{
  "nomeCompleto": "Outro Nome",
  "cpf": "12345678900",
  "cep": "01310100",
  "numeroEndereco": "200"
}
```

**Testes:**
```javascript
pm.test("⚠️ Status 409 Conflict", function() {
    pm.response.to.have.status(409);
});

pm.test("⚠️ Mensagem sobre CPF duplicado", function() {
    var jsonData = pm.response.json();
    pm.expect(jsonData.erro).to.include("CPF");
    pm.expect(jsonData.erro).to.include("cadastrado");
});
```

**Resposta Esperada:**
```json
{
  "erro": "Este CPF já está cadastrado em nossa base."
}
```

---

### 3.6 Completar Perfil - Caso 6: Sem Autenticação

**Descrição:** Chamar endpoint sem Bearer Token

**Request:**
```
POST {{base_url}}/api/clientes/completar-perfil
Content-Type: application/json

{
  "nomeCompleto": "Sem Token",
  "cpf": "12345678901",
  "cep": "01310100",
  "numeroEndereco": "100"
}
```

**Resposta Esperada:**
```
HTTP/1.1 401 Unauthorized
{
  "detail": "Unauthorized"
}
```

---

### 3.7 Completar Perfil - Caso 7: Token Expirado

**Descrição:** Usar token JWT expirado

**Modificar:** Token inválido no header Authorization

```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...EXPIRADO
```

**Resposta Esperada:**
```
HTTP/1.1 401 Unauthorized
```

---

---

## 📊 Tabela de Testes Resumida

| Caso | Endpoint | Método | CEP | Dados Manual | Status | Esperado |
|------|----------|--------|-----|--------------|--------|----------|
| ✅ 1 | validar-cep | POST | 01310100 | - | 200 | precisaDadosManual=false |
| ✅ 2 | validar-cep | POST | 17200000 | - | 200 | precisaDadosManual=true |
| ❌ 3 | validar-cep | POST | 00000000 | - | 200 | Não encontrado |
| ❌ 4 | validar-cep | POST | 1720000 | - | 400 | Formato inválido |
| ✅ 5 | completar | POST | 01310100 | Não | 200 | Criado |
| ✅ 6 | completar | POST | 17200000 | Sim | 200 | Criado |
| ❌ 7 | completar | POST | 17200000 | Não | 400 | Fast-Fail |
| ❌ 8 | completar | POST | 1720000 | - | 400 | CEP inválido |
| ⚠️ 9 | completar | POST | 01310100 | - | 409 | CPF duplicado |
| 🔐 10 | completar | POST | 01310100 | - | 401 | Sem token |

---

## 🔄 Fluxo Completo Automatizado

### Script para Rodar Tudo (Postman - Collection Runner)

1. **Registrar conta**
   - POST /api/auth/registrar
   - Salva access_token

2. **Validar CEP (completo)**
   - POST /api/clientes/validar-cep (01310100)
   - Verifica precisaDadosManual=false

3. **Completar Perfil (CEP completo)**
   - POST /api/clientes/completar-perfil
   - Verifica sucesso 200 OK

4. **Validar CEP (incompleto)**
   - POST /api/clientes/validar-cep (17200000)
   - Verifica precisaDadosManual=true

5. **Completar Perfil (CEP incompleto + dados)**
   - POST /api/clientes/completar-perfil
   - Verifica sucesso 200 OK

6. **Teste Fast-Fail**
   - POST /api/clientes/completar-perfil (sem dados manuais)
   - Verifica erro 400 Bad Request

---

## 📥 Importar Collection no Postman

### Exportar Collection (JSON)

```json
{
  "info": {
    "name": "NexusEcommerce - CEP e Cadastro",
    "description": "Testes PASSO 16 e PASSO 17",
    "version": "1.0.0"
  },
  "item": [
    {
      "name": "Auth - Registrar",
      "request": {
        "method": "POST",
        "url": "{{base_url}}/api/auth/registrar",
        "body": {
          "mode": "raw",
          "raw": "{\"email\": \"{{email}}\", \"senha\": \"{{senha}}\"}"
        }
      }
    },
    {
      "name": "CEP - Validar",
      "request": {
        "method": "POST",
        "url": "{{base_url}}/api/clientes/validar-cep",
        "body": {
          "mode": "raw",
          "raw": "{\"cep\": \"01310100\"}"
        }
      }
    },
    {
      "name": "Perfil - Completar",
      "request": {
        "method": "POST",
        "auth": {
          "type": "bearer",
          "bearer": "{{access_token}}"
        },
        "url": "{{base_url}}/api/clientes/completar-perfil",
        "body": {
          "mode": "raw",
          "raw": "{\"nomeCompleto\": \"Teste\", \"cpf\": \"12345678900\", \"cep\": \"01310100\", \"numeroEndereco\": \"100\"}"
        }
      }
    }
  ]
}
```

---

## ✅ Checklist Final de Testes

- [ ] Validar CEP completo (01310100)
- [ ] Validar CEP incompleto (17200000)
- [ ] Validar CEP não encontrado (00000000)
- [ ] Validar CEP com formato inválido (1720000)
- [ ] Validar CEP com hífen (01310-100)
- [ ] Completar perfil com CEP completo
- [ ] Completar perfil com CEP incompleto + dados manuais
- [ ] Completar perfil com CEP incompleto + SEM dados (fast-fail)
- [ ] Completar perfil com CPF duplicado
- [ ] Completar perfil sem token (401)
- [ ] Completar perfil com token expirado
- [ ] Testes de latência (< 2s por request)
- [ ] Testes de limites (100+ requisições simultâneas)

---

**Guia de Testes Finalizado** ✅
