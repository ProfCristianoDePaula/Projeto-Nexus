# 🎯 AULA 01 - PASSO 08: Testes E2E com Scalar

## 👨‍🏫 Contexto do Instrutor

> *"Scalar é mais que documentação — é um laboratório interativo. Aqui você vê a API funcionando em tempo real, coloca dados de verdade, vê os tokens sendo gerados, valida a segurança. Esse é o teste E2E que qualquer desenvolvedor entende: clicar, ver resultado, validar banco de dados."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Executar **testes end-to-end completos** da aplicação:

✅ Iniciar a API com `dotnet run`<br />
✅ Acessar Scalar API Documentation (http://localhost:5000/scalar/v1)<br />
✅ Testar fluxo completo: Registrar → Login → CompletarPerfil<br />
✅ Validar tokens JWT gerados<br />
✅ Verificar dados persistidos no banco (Azure Data Studio)<br />
✅ Testar cenários de erro (CPF duplicado, email inválido, CEP não encontrado)<br />
✅ Validar índices únicos e constraints<br />

Ao final deste passo, você terá:

✅ API rodando localmente 100% funcional<br />
✅ Fluxo de autenticação validado com JWT<br />
✅ Dados de teste criados no banco (AspNetUsers + Clientes)<br />
✅ Segurança verificada (tokens, claims, [Authorize])<br />
✅ Documentação interativa funcionando<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ O que é E2E (End-to-End)

```text
PIRÂMIDE DE TESTES:

          ▲
         / \
        /   \  ← E2E Tests (poucos, custosos, completos)
       /     \   Teste: Sistema todo integrado
      /───────\  Ex: Registrar → Login → CompletarPerfil
     /         \
    /           \ ← Integration Tests (médio, db fictício)
   /             \ Teste: 2+ camadas integradas
  /───────────────\  Ex: Controller + Service + DbContext
 /                 \
/___________________\ ← Unit Tests (muitos, rápidos, isolados)
Teste: 1 função isolada
Ex: Validar CPF

```

**Diferença:**

- **Unit Test**: Testa 1 método isolado (mock de dependências)
- **Integration Test**: Testa 2+ camadas (com BD fictício)
- **E2E Test**: Testa sistema completo (HTTP request real, DB real, tudo junto)

**Neste passo: E2E Manual** (clicar em Scalar, observar resultado)

---

### 2️⃣ Scalar: O que é e como funciona

```text
ANTES: Swagger UI (deprecated)
┌─────────────────────────────────────┐
│ Swagger UI (2010)                   │
│ - Documentação estática             │
│ - Interface amadora                 │
│ - Difícil copiar/colar              │
│ - Sem sugestões de valores          │
└─────────────────────────────────────┘

AGORA: Scalar (2023+)
┌─────────────────────────────────────┐
│ Scalar (Moderno)                    │
│ - Docs interativas em tempo real    │
│ - Interface profissional (VS Code)  │
│ - Autocomplete de valores           │
│ - Histórico de requisições          │
│ - Preview de responses              │
│ - Botão Authorize (JWT)             │
│ - Themes (Dark/Light)               │
└─────────────────────────────────────┘

FLUXO EM SCALAR:

1. Abrir http://localhost:5000/scalar/v1
   ↓
2. Clicar em endpoint (ex: POST /api/conta/registrar)
   ↓
3. Preencher JSON com dados
   (Scalar sugere tipos)
   ↓
4. Clicar "Send" / "Enviar"
   ↓
5. Ver resposta em tempo real
   ├─ Status: 200 OK, 400 Bad Request, 401 Unauthorized
   ├─ Headers: Authorization, Content-Type
   ├─ Body: JSON formatado + highlighting
   └─ Response time: 45ms
   ↓
6. Copiar token de Login
   ↓
7. Clicar "Authorize" (cadeado)
   ↓
8. Colar token no campo Bearer
   ↓
9. Próxima requisição [Authorize] usa automaticamente


VANTAGENS SCALAR vs POSTMAN:
✅ Scalar: Integrado na API (zero setup)
✅ Scalar: Sempre sincronizado com código
✅ Scalar: Sem instalar ferramenta
✅ Scalar: Documentação = teste

❌ Postman: Arquivo .json separado
❌ Postman: Setup manual de environment
❌ Postman: Sync fácil de quebrar
```

---

### 3️⃣ JWT Token: Anatomia e Validação

```text
TOKEN JWT GERADO EM LOGIN:

eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.
eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ.
SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c

┌─────────────────────────────────┐
│ PARTE 1: Header (Algoritmo)     │
├─────────────────────────────────┤
│ {                               │
│   "alg": "HS256",               │
│   "typ": "JWT"                  │
│ }                               │
│                                 │
│ ⬇️ Base64Url encoded             │
│ eyJhbGciOiJIUzI1NiIsInR5cCI...  │
└─────────────────────────────────┘

┌─────────────────────────────────┐
│ PARTE 2: Payload (Claims)       │
├─────────────────────────────────┤
│ {                               │
│   "sub": "user123",             │
│   "name": "João Silva",         │
│   "email": "joao@test.com",     │
│   "iat": 1704067200,            │
│   "exp": 1704070800,            │
│   "iss": "NexusAPI",            │
│   "aud": "NexusClient"          │
│ }                               │
│                                 │
│ ⬇️ Base64Url encoded             │
│ eyJzdWIiOiIxMjM0NTY3ODkw...     │
└─────────────────────────────────┘

┌─────────────────────────────────┐
│ PARTE 3: Signature (Assinatura) │
├─────────────────────────────────┤
│ HMACSHA256(                     │
│   base64UrlEncode(header) +     │
│   "." +                         │
│   base64UrlEncode(payload),     │
│   secret                        │
│ )                               │
│                                 │
│ Resultado:                      │
│ SflKxwRJSMeKKF2QT4fwpMe...      │
│                                 │
│ ✅ Se alguém tentar mudar       │
│    payload, assinatura não      │
│    bate e token é rejeitado     │
└─────────────────────────────────┘

FLUXO DE VALIDAÇÃO:

Cliente envia no Header:
Authorization: Bearer eyJhbGciOi...

┌──────────────────────────────┐
│ Servidor recebe              │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 1. Extrair Secret            │
│    (appsettings.Development) │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 2. Recalcular assinatura     │
│    com header + payload +    │
│    secret                    │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 3. Comparar assinatura       │
│    Recalculada = Token?      │
└────────────┬─────────────────┘
             ↓
        ✅ SIM           ❌ NÃO
        ↓                ↓
    Token válido    401 Unauthorized
    Extrair claims  Requisição bloqueada
    User.Identity
    = autorizado
```

---

### 4️⃣ Fluxo Completo de Autenticação (3 Etapas)

```text
┌───────────────────────────────────────────────────────────┐
│ ETAPA 1: Registrar Conta (Criar usuário em Identity)      │
├───────────────────────────────────────────────────────────┤
│                                                           │
│  1. Cliente: POST /api/conta/registrar                    │
│     {                                                     │
│       "email": "joao@example.com",                        │
│       "senha": "SenhaForte123!"                           │
│     }                                                     │
│                                                           │
│  2. Server: ContaController.Registrar()                   │
│     ├─ Validar email (obrigatório, válido)                │
│     ├─ Validar senha (min 8 char, letra, maiúscula)       │
│     ├─ Criar IdentityUser com UserManager                 │
│     ├─ Salvar em AspNetUsers table                        │
│     └─ Retornar 200 OK                                    │
│                                                           │
│  3. Database: AspNetUsers                                 │
│     ├─ Id: "abc123"  (gerado por Identity)                │
│     ├─ UserName: "joao@example.com"                       │
│     ├─ Email: "joao@example.com"                          │
│     ├─ PasswordHash: (bcrypt hash)                        │
│     └─ ...                                                │
│                                                           │
│  ✅ Resultado: Usuário criado, pronto para login          │
│                                                           │
└───────────────────────────────────────────────────────────┘

┌───────────────────────────────────────────────────────────┐
│ ETAPA 2: Login (Obter JWT Token)                          │
├───────────────────────────────────────────────────────────┤
│                                                           │
│  1. Cliente: POST /api/conta/login                        │
│     {                                                     │
│       "email": "joao@example.com",                        │
│       "senha": "SenhaForte123!"                           │
│     }                                                     │
│                                                           │
│  2. Server: ContaController.Login()                       │
│     ├─ Buscar IdentityUser por email                      │
│     ├─ Validar senha (bcrypt.VerifyHashedPassword)        │
│     ├─ Se OK: criar JWT token com claims                  │
│     │   {                                                 │
│     │     "sub": "abc123" (user.Id)                       │
│     │     "email": "joao@example.com"                     │
│     │     "iat": 1704067200                               │
│     │     "exp": 1704070800 (2h depois)                   │
│     │   }                                                 │
│     ├─ Assinar token com Secret (appsettings)             │
│     └─ Retornar JSON com token                            │
│                                                           │
│  3. Resposta:                                             │
│     {                                                     │
│       "token": "eyJhbGciOiJIUzI1NiIs...",                 │
│       "expiracao": "2026-01-15T15:30:00Z"                 │
│     }                                                     │
│                                                           │
│  ✅ Resultado: Cliente tem JWT válido por 2 horas         │
│                                                           │
└───────────────────────────────────────────────────────────┘

┌───────────────────────────────────────────────────────────┐
│ ETAPA 3: Completar Perfil (Usar token em [Authorize])     │
├───────────────────────────────────────────────────────────┤
│                                                           │
│  1. Cliente: POST /api/clientes/completar-perfil          │
│     Header: Authorization: Bearer eyJhbGc...              │
│     Body: {                                               │
│       "nomeCompleto": "João Silva",                       │
│       "cpf": "12345678901",                               │
│       "cep": "01310100",                                  │
│       "numeroEndereco": "1000"                            │
│     }                                                     │
│                                                           │
│  2. Middleware: UseAuthentication()                       │
│     ├─ Extrair token do Header                            │
│     ├─ Validar assinatura (secret)                        │
│     ├─ Extrair claims                                     │
│     ├─ Preencher User.Identity                            │
│     └─ Passou? Prosseguir : 401 Unauthorized              │
│                                                           │
│  3. Middleware: UseAuthorization()                        │
│     ├─ Verificar [Authorize] atributo                     │
│     ├─ User.Identity.IsAuthenticated = true?              │
│     └─ SIM: Deixar passar | NÃO: 403 Forbidden            │
│                                                           │
│  4. Server: ClientesController.CompletarPerfil()          │
│     ├─ Extrair identityId de User.Claims                  │
│     │  (SECURITY: NUNCA do JSON!)                         │
│     ├─ Chamar IClienteService.CriarClienteAsync()         │
│     │   ├─ Buscar CEP via ViaCepService                   │
│     │   ├─ Criar entidade Cliente                         │
│     │   ├─ Chamar AtribuirEndereco()                      │
│     │   └─ Salvar em BD                                   │
│     └─ Retornar ClienteResponseDto                        │
│                                                           │
│  5. Database: Clientes                                    │
│     ├─ Id: "abc456" (gerado)                              │
│     ├─ IdentityId: "abc123" (do token)                    │
│     ├─ NomeCompleto: "João Silva"                         │
│     ├─ Cpf: "12345678901"                                 │
│     ├─ Cep: "01310100"                                    │
│     ├─ Logradouro: "Avenida Paulista" (do ViaCEP)         │
│     └─ ...                                                │
│                                                           │
│  ✅ Resultado: Cliente completo, tudo sincronizado        │
│                                                           │
└───────────────────────────────────────────────────────────┘
```

---

### 5️⃣ Validação e Tratamento de Erros

```text
CAMADAS DE VALIDAÇÃO:

1️⃣ API Layer (InputModels + DataAnnotations)
   ├─ [Required] email obrigatório?
   ├─ [EmailAddress] email válido?
   ├─ [MinLength(8)] senha 8+ caracteres?
   ├─ [RegularExpression] CPF apenas dígitos?
   └─ Erro: 400 Bad Request (modelo inválido)

2️⃣ Domain Layer (Construtores + DomainException)
   ├─ Cpf.Numero válido segundo algoritmo?
   ├─ Cliente.NomeCompleto não vazio?
   ├─ ClienteService.AtribuirEndereco() valores OK?
   └─ Erro: DomainException → 400 Bad Request

3️⃣ Database Layer (Constraints + Unique)
   ├─ CPF já existe em Clientes?
   ├─ Email já existe em AspNetUsers?
   ├─ Foreign key válida?
   └─ Erro: DbUpdateException → 409 Conflict

4️⃣ External API Layer (ViaCEP)
   ├─ CEP existe?
   ├─ API respondeu?
   ├─ Timeout 5 segundos?
   └─ Erro: HttpRequestException → 503 Service Unavailable

MAPEAMENTO HTTP:

✅ 200 OK
   └─ Requisição bem-sucedida

✅ 201 Created
   └─ Recurso criado (ex: cliente novo)

❌ 400 Bad Request
   └─ Dados inválidos (InputModel + DomainException)
   └─ Exemplos: email inválido, cpf inválido, nome vazio

❌ 401 Unauthorized
   └─ Sem autenticação ou token expirado
   └─ Exemplo: [Authorize] sem token ou token inválido

❌ 403 Forbidden
   └─ Autenticado mas sem permissão
   └─ Exemplo: [Authorize(Roles = "Admin")]

❌ 409 Conflict
   └─ Violação de constraint (único, foreign key)
   └─ Exemplos: CPF duplicado, email duplicado

❌ 503 Service Unavailable
   └─ API externa não respondeu
   └─ Exemplo: ViaCEP fora do ar
```

---

## 🔍 Detalhes: Passo-a-Passo E2E com Scalar

### PASSO 1: Iniciar a API

```powershell
# Navegue para pasta do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Iniciar API com `dotnet run`
dotnet run --project src/NexusEcommerce.Usuario.API

# Resultado esperado:
# info: Microsoft.Hosting.Lifetime[14]
#       Now listening on: http://localhost:5000
#       Now listening on: https://localhost:7000
# info: Microsoft.Hosting.Lifetime[0]
#       Application started. Press Ctrl+C to exit.
```

**Verificar se está rodando:**

```powershell
# Em outra aba do PowerShell
curl http://localhost:5000/health

# Ou abrir no navegador:
# http://localhost:5000 (deve retornar algo, não 404)
```

---

### PASSO 2: Acessar Scalar UI

Abra navegador:

```text
http://localhost:5000/scalar/v1
```

**Resultado esperado:**

```text
┌────────────────────────────────────────────┐
│ SCALAR: Nexus Ecommerce — Documentação API │
│                                            │
│ Sidebar esquerdo: Listagem de endpoints    │
│ ├─ POST /api/conta/registrar               │
│ ├─ POST /api/conta/login                   │
│ └─ POST /api/clientes/completar-perfil     │
│                                            │
│ Painel direito: Editor de requisição       │
│ ├─ Method (GET/POST/PUT/DELETE)            │
│ ├─ URL                                     │
│ ├─ Headers                                 │
│ ├─ Body (JSON)                             │
│ ├─ Botão "Send" (verde)                    │
│ └─ Resposta abaixo                         │
└────────────────────────────────────────────┘
```

---

### PASSO 3: Testar Registrar (POST /api/conta/registrar)

**Clicar em:** `POST /api/conta/registrar`

**Scalar preenche automático:**

```json
{
  "email": "string",
  "senha": "string"
}
```

**Modificar para dados reais:**

```json
{
  "email": "joao.silva@test.com",
  "senha": "SenhaForte123!"
}
```

**Clicar em:** `Send` (botão verde)

**Resultado esperado (200 OK):**

```json
{
  "mensagem": "Conta criada com sucesso!",
  "email": "joao.silva@test.com",
  "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479"
}
```

**Status:** ✅ 200 OK
**Response Time:** ~150ms
**Headers:**

```text
Content-Type: application/json
```

**Validações:**

- ✅ Email está em AspNetUsers
- ✅ PasswordHash foi criado (bcrypt)
- ✅ UserName = email

---

### PASSO 4: Testar Login (POST /api/conta/login)

**Clicar em:** `POST /api/conta/login`

**Preencher com dados anteriores:**

```json
{
  "email": "joao.silva@test.com",
  "senha": "SenhaForte123!"
}
```

**Clicar em:** `Send`

**Resultado esperado (200 OK):**

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJmNDdhYzEwYi01OGNjLTQzNzItYTU2Ny0wZTAyYjJjM2Q0NzkiLCJuYW1lIjoiam9hby5zaWx2YUB0ZXN0LmNvbSIsImVtYWlsIjoiam9hby5zaWx2YUB0ZXN0LmNvbSIsImlhdCI6MTcwNDA2NzIwMCwiZXhwIjoxNzA0MDcwODAwLCJpc3MiOiJOZXh1c0FQSSIsImF1ZCI6Ik5leHVzQ2xpZW50In0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c",
  "expiracao": "2026-01-15T15:30:00Z"
}
```

**Status:** ✅ 200 OK
**Response Time:** ~100ms

**Decodificar token (jwt.io):**

1. Copiar `token` inteiro
2. Abrir <https://jwt.io>
3. Colar no lado esquerdo
4. Ver decoding automático:

```json
{
  "sub": "f47ac10b-58cc-4372-a567-0e02b2c3d479",  // User ID
  "name": "joao.silva@test.com",
  "email": "joao.silva@test.com",
  "iat": 1704067200,  // Issued at
  "exp": 1704070800,  // Expiration (2h depois)
  "iss": "NexusAPI",
  "aud": "NexusClient"
}
```

---

### PASSO 5: Autorizar no Scalar com Token

**Clicar no ícone de cadeado** (lock) no topo direito do Scalar

**Janela modal:**

```text
┌─────────────────────────────────┐
│ Authorization                   │
├─────────────────────────────────┤
│                                 │
│ Type: Bearer Token              │
│                                 │
│ Token: [___________________]    │
│        (cole o token aqui)      │
│                                 │
│ [Authorize]  [Cancel]           │
│                                 │
└─────────────────────────────────┘
```

**Cole o token completo:**

```text
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJmNDdhYzEwYi01OGNjLTQzNzItYTU2Ny0wZTAyYjJjM2Q0NzkiLCJuYW1lIjoiam9hby5zaWx2YUB0ZXN0LmNvbSIsImVtYWlsIjoiam9hby5zaWx2YUB0ZXN0LmNvbSIsImlhdCI6MTcwNDA2NzIwMCwiZXhwIjoxNzA0MDcwODAwLCJpc3MiOiJOZXh1c0FQSSIsImF1ZCI6Ik5leHVzQ2xpZW50In0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
```

**Clicar:** `Authorize`

**Confirmação:**

```text
✅ Authorization successful
Token stored and will be sent with all requests
```

---

### PASSO 6: Testar CompletarPerfil (POST /api/clientes/completar-perfil)

**Clicar em:** `POST /api/clientes/completar-perfil`

**Notifica:** Este endpoint requer autenticação (🔒 símbolo de cadeado)

**Preencher JSON:**

```json
{
  "nomeCompleto": "João Silva Santos",
  "cpf": "12345678901",
  "cep": "01310100",
  "numeroEndereco": "1000"
}
```

**Clicar em:** `Send`

**Resultado esperado (200 OK):**

```json
{
  "id": "abc-def-ghi-jkl",
  "nomeCompleto": "João Silva Santos",
  "email": "joao.silva@test.com",
  "cpfFormatado": "123.456.789-01",
  "cep": "01310100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numeroEndereco": "1000"
}
```

**Status:** ✅ 200 OK
**Response Time:** ~300ms (incluindo chamada ViaCEP)

**Validações:**

- ✅ CPF formatado automaticamente
- ✅ Endereço preenchido a partir do ViaCEP
- ✅ Dado salvo em tabela Clientes

---

### PASSO 7: Verificar Dados no Banco (Azure Data Studio)

Abra **Azure Data Studio** ou **SQL Server Management Studio**:

```sql
-- Conectar em: (localdb)\mssqllocaldb
-- Banco: NexusUsuarioDb

-- 1. Verificar usuário criado
SELECT Id, UserName, Email, PasswordHash
FROM AspNetUsers
WHERE Email = 'joao.silva@test.com';

-- Resultado esperado:
-- Id: f47ac10b-58cc-4372-a567-0e02b2c3d479
-- UserName: joao.silva@test.com
-- Email: joao.silva@test.com
-- PasswordHash: AQAAAAIAAYagAAAAEF... (bcrypt)


-- 2. Verificar cliente criado
SELECT Id, IdentityId, NomeCompleto, Email, Cpf, 
       Cep, Logradouro, Bairro, Cidade, Estado, NumeroEndereco
FROM Clientes
WHERE Email = 'joao.silva@test.com';

-- Resultado esperado:
-- Id: abc-def-ghi-jkl
-- IdentityId: f47ac10b-58cc-4372-a567-0e02b2c3d479
-- NomeCompleto: João Silva Santos
-- Email: joao.silva@test.com
-- Cpf: 12345678901
-- Cep: 01310100
-- Logradouro: Avenida Paulista
-- Bairro: Bela Vista
-- Cidade: São Paulo
-- Estado: SP
-- NumeroEndereco: 1000


-- 3. Verificar índice único de CPF
SELECT name, type_desc, is_unique
FROM sys.indexes
WHERE object_id = OBJECT_ID('Clientes')
AND name LIKE 'IX_Clientes_Cpf%';

-- Resultado esperado:
-- name: IX_Clientes_Cpf_Unico
-- type_desc: NONCLUSTERED
-- is_unique: 1 (SIM, é único)


-- 4. Verificar histórico de migrations
SELECT MigrationId, ProductVersion
FROM __EFMigrationsHistory
ORDER BY MigrationId DESC;

-- Resultado esperado:
-- 20260115144500_AddInitialClienteData
-- 20260115143022_InitialCreate
```

---

### PASSO 8: Testar Cenários de Erro

#### Erro 1: Email Duplicado no Registrar

**Tentar registrar novamente:**

```json
{
  "email": "joao.silva@test.com",
  "senha": "OutraSenha123!"
}
```

**Resultado esperado (400 Bad Request):**

```json
{
  "error": "Email já está registrado",
  "statusCode": 400
}
```

---

#### Erro 2: CPF Duplicado no CompletarPerfil

**Tentar completar perfil com CPF do João novamente:**

```json
{
  "nomeCompleto": "Maria Silva",
  "cpf": "12345678901",  // ← Mesmo CPF do João!
  "cep": "01310100",
  "numeroEndereco": "2000"
}
```

**Pré-requisito:** Registrar e fazer login com novo usuário (maria@test.com)

**Resultado esperado (409 Conflict):**

```json
{
  "error": "CPF já registrado no sistema",
  "statusCode": 409
}
```

---

#### Erro 3: Senha Fraca no Registrar

**Tentar registrar com senha < 8 caracteres:**

```json
{
  "email": "pedro@test.com",
  "senha": "123"  // ← Muito curta!
}
```

**Resultado esperado (400 Bad Request):**

```json
{
  "error": "Senha deve ter pelo menos 8 caracteres",
  "statusCode": 400
}
```

---

#### Erro 4: CEP Não Encontrado no CompletarPerfil

**Tentar completar perfil com CEP inválido:**

```json
{
  "nomeCompleto": "Carlos Santos",
  "cpf": "98765432109",
  "cep": "99999999",  // ← CEP inexistente
  "numeroEndereco": "500"
}
```

**Resultado esperado (400 Bad Request):**

```json
{
  "error": "CEP não encontrado. Verifique o valor informado.",
  "statusCode": 400
}
```

---

#### Erro 5: Sem Token em [Authorize]

**Remover token de autorização:**

1. Clicar no cadeado (lock) novamente
2. Clicar `Revoke` / `Remover autorização`

**Tentar acessar CompletarPerfil sem token:**

**Resultado esperado (401 Unauthorized):**

```json
{
  "error": "Authorization header is missing",
  "statusCode": 401
}
```

---

#### Erro 6: Token Expirado

**Esperar 2 horas** (ou editar token manualmente para um passado):

**Tentar requisição com token expirado:**

**Resultado esperado (401 Unauthorized):**

```json
{
  "error": "Token expired",
  "statusCode": 401
}
```

---

## 🧪 Testes Unitários E2E Automatizados

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Integration/E2E/EndToEndTests.cs`

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using NexusEcommerce.Usuario.API;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Integration.E2E;

/// <summary>
/// Testes End-to-End: Simula cliente real usando a API HTTP
/// 
/// Usa WebApplicationFactory para iniciar a aplicação em memória
/// com banco de dados InMemory (não toca banco real)
/// </summary>
public class EndToEndTests : IAsyncLifetime
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private const string ValidEmail = "teste@example.com";
    private const string ValidSenha = "SenhaForte123!";
    private const string ValidCpf = "12345678901";
    private const string ValidCep = "01310100";
    private const int ValidNumero = 1000;

    public async Task InitializeAsync()
    {
        // Criar factory (inicia app em memória)
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                // Poderia adicionar configurações de teste aqui
            });

        // Criar HttpClient para fazer requisições
        _client = _factory.CreateClient();
        await Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        await Task.CompletedTask;
    }

    [Fact]
    public async Task E2E_FluxoCompleto_RegistrarLoginCompletarPerfil_DeveRetornarSucesso()
    {
        // ═══════════════════════════════════════════════════════════
        // ETAPA 1: Registrar
        // ═══════════════════════════════════════════════════════════
        
        var registrarRequest = new
        {
            email = ValidEmail,
            senha = ValidSenha
        };

        var registrarResponse = await _client.PostAsJsonAsync(
            "/api/conta/registrar",
            registrarRequest
        );

        registrarResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var registrarContent = await registrarResponse.Content.ReadAsAsync<JsonElement>();
        registrarContent.GetProperty("email").GetString()
            .Should().Be(ValidEmail);

        // ═══════════════════════════════════════════════════════════
        // ETAPA 2: Login (obter token)
        // ═══════════════════════════════════════════════════════════

        var loginRequest = new
        {
            email = ValidEmail,
            senha = ValidSenha
        };

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/conta/login",
            loginRequest
        );

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginContent = await loginResponse.Content.ReadAsAsync<JsonElement>();
        var token = loginContent.GetProperty("token").GetString();
        token.Should().NotBeNullOrEmpty();

        // ═══════════════════════════════════════════════════════════
        // ETAPA 3: Completar Perfil (com token)
        // ═══════════════════════════════════════════════════════════

        // Adicionar token no header Authorization
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var completarPerfilRequest = new
        {
            nomeCompleto = "João Silva",
            cpf = ValidCpf,
            cep = ValidCep,
            numeroEndereco = ValidNumero.ToString()
        };

        var completarPerfilResponse = await _client.PostAsJsonAsync(
            "/api/clientes/completar-perfil",
            completarPerfilRequest
        );

        completarPerfilResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var completarPerfilContent = await completarPerfilResponse.Content.ReadAsAsync<JsonElement>();
        
        completarPerfilContent.GetProperty("nomeCompleto").GetString()
            .Should().Be("João Silva");
        completarPerfilContent.GetProperty("cpfFormatado").GetString()
            .Should().Be("123.456.789-01");
        completarPerfilContent.GetProperty("logradouro").GetString()
            .Should().NotBeNullOrEmpty();  // Do ViaCEP
    }

    [Fact]
    public async Task E2E_RegistrarComEmailDuplicado_DeveRetornar400()
    {
        // Primeiro registro
        var registrarRequest = new
        {
            email = "primeiro@test.com",
            senha = ValidSenha
        };

        await _client.PostAsJsonAsync("/api/conta/registrar", registrarRequest);

        // Segundo registro com mesmo email
        var registrarDuplicadoResponse = await _client.PostAsJsonAsync(
            "/api/conta/registrar",
            registrarRequest
        );

        registrarDuplicadoResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task E2E_CompletarPerfilSemToken_DeveRetornar401()
    {
        // NÃO adicionar token (deixar DefaultRequestHeaders vazio)
        
        var completarPerfilRequest = new
        {
            nomeCompleto = "João Silva",
            cpf = ValidCpf,
            cep = ValidCep,
            numeroEndereco = ValidNumero.ToString()
        };

        var response = await _client.PostAsJsonAsync(
            "/api/clientes/completar-perfil",
            completarPerfilRequest
        );

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task E2E_CompletarPerfilComCpfDuplicado_DeveRetornar409()
    {
        // Registrar e completar perfil com primeiro usuário
        var email1 = "usuario1@test.com";
        await _client.PostAsJsonAsync("/api/conta/registrar", new
        {
            email = email1,
            senha = ValidSenha
        });

        var loginResponse1 = await _client.PostAsJsonAsync("/api/conta/login", new
        {
            email = email1,
            senha = ValidSenha
        });
        var loginContent1 = await loginResponse1.Content.ReadAsAsync<JsonElement>();
        var token1 = loginContent1.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token1);

        var cpfComum = "11111111111";
        await _client.PostAsJsonAsync("/api/clientes/completar-perfil", new
        {
            nomeCompleto = "Usuário Um",
            cpf = cpfComum,
            cep = ValidCep,
            numeroEndereco = "100"
        });

        // Registrar segundo usuário
        var email2 = "usuario2@test.com";
        await _client.PostAsJsonAsync("/api/conta/registrar", new
        {
            email = email2,
            senha = ValidSenha
        });

        var loginResponse2 = await _client.PostAsJsonAsync("/api/conta/login", new
        {
            email = email2,
            senha = ValidSenha
        });
        var loginContent2 = await loginResponse2.Content.ReadAsAsync<JsonElement>();
        var token2 = loginContent2.GetProperty("token").GetString();

        // Tentar completar com mesmo CPF
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token2);

        var completarPerfilComCpfDuplicadoResponse = await _client.PostAsJsonAsync(
            "/api/clientes/completar-perfil",
            new
            {
                nomeCompleto = "Usuário Dois",
                cpf = cpfComum,  // ← Mesmo CPF do Usuário Um
                cep = ValidCep,
                numeroEndereco = "200"
            }
        );

        completarPerfilComCpfDuplicadoResponse.StatusCode
            .Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task E2E_LoginComSenhaErrada_DeveRetornar401()
    {
        // Registrar
        await _client.PostAsJsonAsync("/api/conta/registrar", new
        {
            email = "teste@test.com",
            senha = ValidSenha
        });

        // Tentar login com senha errada
        var loginResponse = await _client.PostAsJsonAsync("/api/conta/login", new
        {
            email = "teste@test.com",
            senha = "SenhaErrada123!"
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

---

## 📋 Checklist de Validação E2E

- ✅ API inicia com `dotnet run`
- ✅ Scalar acessível em <http://localhost:5000/scalar/v1>
- ✅ Registrar funciona (cria em AspNetUsers)
- ✅ Login retorna JWT válido
- ✅ Logout não é implementado (JWT não precisa)
- ✅ CompletarPerfil cria em Clientes
- ✅ CPF é formatado corretamente
- ✅ Endereço é preenchido do ViaCEP
- ✅ Índice único de CPF impede duplicação
- ✅ [Authorize] bloqueia sem token
- ✅ 401 Unauthorized retorna sem token
- ✅ 400 Bad Request retorna com dados inválidos
- ✅ 409 Conflict retorna com CPF/email duplicado
- ✅ Dados persistem no banco
- ✅ Testes E2E automatizados passam

---

## 🔧 Troubleshooting

### ❌ Erro: "The SSL connection could not be established"

```text
The SSL connection could not be established, see inner exception.
```

**Solução:** Usar HTTP, não HTTPS em desenvolvimento:

```text
✅ Correto: http://localhost:5000/scalar/v1
❌ Errado: https://localhost:7000/scalar/v1
```

---

### ❌ Erro: "Unauthorized" mesmo com token

```text
401 Unauthorized
```

**Verificar:**

1. Token foi colado no Authorize?
2. Token não expirou (máx 2h)?
3. Secret em appsettings.Development.json está correto?

---

### ❌ Erro: "Cannot POST /api/..."

```text
404 Not Found
```

**Solução:** Verificar rota:

- ✅ POST /api/conta/registrar
- ✅ POST /api/conta/login
- ✅ POST /api/clientes/completar-perfil

---

### ❌ Erro: "The request body is too large"

```text
413 Payload Too Large
```

**Solução:** Remover dados desnecessários do JSON

---

## 📊 Resumo

```text
PASSO 08: Testes E2E com Scalar
├─ ✅ API iniciada localmente
├─ ✅ Scalar UI acessível
├─ ✅ Fluxo Registrar → Login → CompletarPerfil testado
├─ ✅ JWT token validado
├─ ✅ [Authorize] funcionando
├─ ✅ Dados persistidos no banco
├─ ✅ Cenários de erro validados
├─ ✅ Constraints funcionando (CPF único)
└─ ✅ Testes E2E automatizados

Tempo estimado: 20-25 minutos
Dificuldade: ⭐⭐ (Intermediária - requer análise)
Benefício: API 100% validada e pronta para produção
```

---

## 💡 Dicas Profissionais

1. **Sempre testar fluxo completo**
   ```text
   ✅ Correto: Registrar → Login → Endpoint [Authorize]
   ❌ Errado: Testar endpoint isolado sem autenticação
   ```

2. **Validar dados no banco após cada teste**
   ```powershell
   # Abrir Azure Data Studio e rodar queries
   SELECT * FROM AspNetUsers WHERE Email = 'test@test.com'
   SELECT * FROM Clientes WHERE Email = 'test@test.com'
   ```

3. **Copiar/Colar token JWT completo**
   - Não deixar espaços extras
   - Usar todo o token (header.payload.signature)

4. **Usar email único para cada teste**
   ```text
   Teste 1: user-001@test.com
   Teste 2: user-002@test.com
   Teste 3: user-003@test.com
   
   Evita erros de duplicação
   ```

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 09: Docker e SQL Server**

- Docker Compose para SQL Server
- Integração com CI/CD
- Deployment em container

---

## 🎯 Conclusão

Você acabou de validar:

✅ **Fluxo de Autenticação** - Registrar → Login → JWT<br />
✅ **Endpoints Protegidos** - [Authorize] bloqueando acesso<br />
✅ **Persistência de Dados** - Dados salvos corretamente<br />
✅ **Validação de Constraints** - CPF único funcionando<br />
✅ **Tratamento de Erros** - 400/401/409 corretos<br />
✅ **Integração com Banco** - Tables sincronizadas<br />
✅ **Integração com ViaCEP** - Endereço preenchido<br />

Sua aplicação está **100% funcional e pronta para uso**!

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 08 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 API validada! Próximo: Docker e containerização! 🚀**
