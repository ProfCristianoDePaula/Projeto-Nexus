# PASSO 15 - Guia de Testes Completo

## 📝 Cenários de Teste

### Cenário 1: Registro Bem-Sucedido ✅

**Descrição:** Novo usuário se registra com email e senha válidos

**Pré-requisitos:**
- Servidor rodando em `http://localhost:5000`
- Email deve ser único (não existir no banco)
- Senha deve ter mínimo 8 caracteres

**Passos:**

1. **Preparar requisição**
```http
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "joao.silva@example.com",
  "senha": "Senha@2025123"
}
```

2. **Executar**
   - Via Postman: Clicar "Send"
   - Via cURL:
   ```bash
   curl -X POST "http://localhost:5000/api/auth/registrar" \
     -H "Content-Type: application/json" \
     -d '{
       "email": "joao.silva@example.com",
       "senha": "Senha@2025123"
     }'
   ```
   - Via Swagger: http://localhost:5000/swagger → Localizar endpoint → Try it out → Execute

3. **Resultado esperado**
   - **Status HTTP:** `200 OK`
   - **Body:**
   ```json
   {
     "mensagem": "Conta criada com sucesso! Complete seu perfil para realizar compras."
   }
   ```

4. **Validar**
   - ✅ Mensagem de sucesso retornada
   - ✅ Usuário criado no Identity (AspNetUsers)
   - ✅ Cliente criado no banco (Clientes)
   - ✅ Role padrão atribuído: "Cliente"
   - ✅ Email armazenado corretamente

**Como verificar no banco:**
```sql
-- SQL Server / PostgreSQL / MySQL
SELECT * FROM AspNetUsers WHERE Email = 'joao.silva@example.com';
SELECT * FROM Clientes WHERE Email = 'joao.silva@example.com';

-- Resultado esperado:
-- AspNetUsers: Id, UserName=joao.silva@example.com, Email=joao.silva@example.com
-- Clientes: IdentityId (FK), Email, Role='Cliente'
```

---

### Cenário 2: Email Duplicado ❌

**Descrição:** Tentativa de registrar com email que já existe

**Pré-requisitos:**
- Email "joao.silva@example.com" já existe (do Cenário 1)

**Passos:**

1. **Preparar requisição**
```http
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "joao.silva@example.com",
  "senha": "OutraSenha@2025456"
}
```

2. **Executar**
   - Via Postman: Clicar "Send"

3. **Resultado esperado**
   - **Status HTTP:** `400 Bad Request`
   - **Body:**
   ```json
   {
     "erro": "Email já cadastrado."
   }
   ```

4. **Validar**
   - ✅ Erro específico retornado
   - ✅ Novo usuário NÃO foi criado
   - ✅ Banco mantém integridade (nenhuma duplicata)

---

### Cenário 3: Email Vazio ❌

**Descrição:** Registro com campo email vazio

**Pré-requisitos:**
- Nenhum

**Passos:**

1. **Preparar requisição**
```http
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "",
  "senha": "Senha@2025123"
}
```

2. **Executar**

3. **Resultado esperado**
   - **Status HTTP:** `400 Bad Request`
   - **Body (via ModelState validation):**
   ```json
   {
     "erros": {
       "email": ["The email field is required."]
     }
   }
   ```

4. **Validar**
   - ✅ Validação automática ([ApiController])
   - ✅ Nenhum usuário criado
   - ✅ Mensagem genérica de validação

---

### Cenário 4: Senha Vazia ❌

**Descrição:** Registro com campo senha vazio

**Pré-requisitos:**
- Nenhum

**Passos:**

1. **Preparar requisição**
```http
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "maria@example.com",
  "senha": ""
}
```

2. **Executar**

3. **Resultado esperado**
   - **Status HTTP:** `400 Bad Request`
   - **Body:**
   ```json
   {
     "erros": {
       "senha": ["The senha field is required."]
     }
   }
   ```

4. **Validar**
   - ✅ Validação automática
   - ✅ Nenhum usuário criado

---

### Cenário 5: Senha Muito Curta ❌

**Descrição:** Registro com senha menor que 8 caracteres

**Pré-requisitos:**
- Nenhum

**Passos:**

1. **Preparar requisição**
```http
POST http://localhost:5000/api/auth/registrar
Content-Type: application/json

{
  "email": "pedro@example.com",
  "senha": "123"
}
```

2. **Executar**

3. **Resultado esperado**
   - **Status HTTP:** `400 Bad Request`
   - **Body:**
   ```json
   {
     "erro": "Erro ao criar usuário: Passwords must be at least 8 characters."
   }
   ```

4. **Validar**
   - ✅ ASP.NET Identity valida força da senha
   - ✅ Nenhum usuário criado
   - ✅ Erro específico do Identity retornado

---

### Cenário 6: Login Após Registro ✅

**Descrição:** Fazer login com conta recém-registrada

**Pré-requisitos:**
- Usuário "joao.silva@example.com" registrado (Cenário 1)
- Email confirmado (ou verificar se é obrigatório)

**Passos:**

1. **Preparar requisição de login**
```http
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "joao.silva@example.com",
  "senha": "Senha@2025123"
}
```

2. **Executar**

3. **Resultado esperado**
   - **Status HTTP:** `200 OK`
   - **Body:**
   ```json
   {
     "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiI2ZDQ1YTMzNS1hZjM0LTRlY2ItOTE2OC1kNTg1MDdjMzdhZmEiLCJlbWFpbCI6Impvby5zaWx2YUBleGFtcGxlLmNvbSIsInJvbGUiOiJDbGllbnRlIiwiaWF0IjoxNzEyOTY0NzUwLCJleHAiOjE3MTI5NjgzNTB9.xxx",
     "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
     "expiracaoAccessToken": "2025-04-13T16:45:00Z",
     "usuario": "joao",
     "role": "Cliente"
   }
   ```

4. **Validar**
   - ✅ Access token retornado (JWT)
   - ✅ Refresh token retornado
   - ✅ Role correto: "Cliente"
   - ✅ Nome do usuário retornado
   - ✅ Hora de expiração do token

---

### Cenário 7: Senha Incorreta ❌

**Descrição:** Tentativa de login com senha errada

**Pré-requisitos:**
- Usuário "joao.silva@example.com" registrado

**Passos:**

1. **Preparar requisição**
```http
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "joao.silva@example.com",
  "senha": "SenhaErrada123"
}
```

2. **Executar**

3. **Resultado esperado**
   - **Status HTTP:** `400 Bad Request`
   - **Body:**
   ```json
   {
     "erro": "Email ou senha inválidos."
   }
   ```

4. **Validar**
   - ✅ Erro genérico (não revela se email existe)
   - ✅ Nenhum token gerado
   - ✅ Segurança: não diferencia entre email/senha inválida

---

## 🧪 Testes Automatizados (Recomendado)

### Unit Test: `AutenticacaoService.RegistrarAsync`

```csharp
using NUnit.Framework;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Infrastructure.Services;

[TestFixture]
public class AutenticacaoServiceTests
{
    private IAutenticacaoService _service;
    private IDbContext _context;
    private UserManager<IdentityUser> _userManager;
    
    [SetUp]
    public void Setup()
    {
        // Configurar mock/substituto de contexto
        // Injetar dependências
    }
    
    [Test]
    [Category("Registrar")]
    public async Task RegistrarAsync_ComEmailESenhaValidos_DeveRetornarSucesso()
    {
        // Arrange
        var email = "teste@example.com";
        var senha = "Senha123!";
        
        // Act
        var resultado = await _service.RegistrarAsync(email, senha);
        
        // Assert
        Assert.That(resultado, Is.Not.Null);
        Assert.That(resultado.Mensagem, Does.Contain("sucesso"));
    }
    
    [Test]
    [Category("Registrar")]
    public async Task RegistrarAsync_ComEmailDuplicado_DeveLancarArgumentException()
    {
        // Arrange
        var email = "existente@example.com";
        var senha1 = "Senha123!";
        var senha2 = "OutraSenha456!";
        
        // Registrar primeira vez
        await _service.RegistrarAsync(email, senha1);
        
        // Act & Assert
        var ex = Assert.ThrowsAsync<ArgumentException>(
            () => _service.RegistrarAsync(email, senha2));
        
        Assert.That(ex.Message, Does.Contain("Email já cadastrado"));
    }
    
    [Test]
    [Category("Registrar")]
    public async Task RegistrarAsync_ComEmailVazio_DeveLancarArgumentException()
    {
        // Arrange
        var email = "";
        var senha = "Senha123!";
        
        // Act & Assert
        var ex = Assert.ThrowsAsync<ArgumentException>(
            () => _service.RegistrarAsync(email, senha));
        
        Assert.That(ex.Message, Does.Contain("Email é obrigatório"));
    }
    
    [Test]
    [Category("Registrar")]
    public async Task RegistrarAsync_ComSenhaVazia_DeveLancarArgumentException()
    {
        // Arrange
        var email = "teste@example.com";
        var senha = "";
        
        // Act & Assert
        var ex = Assert.ThrowsAsync<ArgumentException>(
            () => _service.RegistrarAsync(email, senha));
        
        Assert.That(ex.Message, Does.Contain("Senha é obrigatória"));
    }
    
    [Test]
    [Category("Registrar")]
    public async Task RegistrarAsync_ComSenhaFraca_DeveLancarArgumentException()
    {
        // Arrange
        var email = "teste@example.com";
        var senha = "123"; // Muito curta
        
        // Act & Assert
        var ex = Assert.ThrowsAsync<ArgumentException>(
            () => _service.RegistrarAsync(email, senha));
        
        Assert.That(ex.Message, Does.Contain("Erro ao criar usuário"));
    }
}
```

### Integration Test: Endpoint `/api/auth/registrar`

```csharp
using NUnit.Framework;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;

[TestFixture]
public class AuthControllerTests
{
    private HttpClient _client;
    private WebApplicationFactory<Program> _factory;
    
    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }
    
    [Test]
    [Category("Registro")]
    public async Task PostRegistrar_ComDadosValidos_Retorna200Ok()
    {
        // Arrange
        var modelo = new
        {
            email = "integracao@example.com",
            senha = "SenhaIntegracao123!"
        };
        
        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/registrar", modelo);
        
        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        
        var content = await response.Content.ReadAsAsync<dynamic>();
        Assert.That(content.mensagem, Does.Contain("sucesso"));
    }
    
    [Test]
    [Category("Registro")]
    public async Task PostRegistrar_ComEmailDuplicado_Retorna400BadRequest()
    {
        // Arrange
        var modelo = new
        {
            email = "duplicado@example.com",
            senha = "Senha123!"
        };
        
        // Registrar primeira vez
        await _client.PostAsJsonAsync("/api/auth/registrar", modelo);
        
        // Act - Tentar registrar novamente
        var response = await _client.PostAsJsonAsync("/api/auth/registrar", modelo);
        
        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
    
    [Test]
    [Category("Registro")]
    public async Task PostRegistrar_ComEmailVazio_Retorna400BadRequest()
    {
        // Arrange
        var modelo = new
        {
            email = "",
            senha = "Senha123!"
        };
        
        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/registrar", modelo);
        
        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
```

---

## 📊 Matriz de Testes

| Cenário | Entrada | Saída Esperada | Status |
|---------|---------|----------------|--------|
| Email válido | email + senha | 200 OK | ✅ |
| Email duplicado | email + senha | 400 | ✅ |
| Email vazio | "" + senha | 400 | ✅ |
| Senha vazia | email + "" | 400 | ✅ |
| Senha curta | email + "123" | 400 | ✅ |
| Login após registro | email + senha | 200 OK (tokens) | ✅ |
| Login com senha errada | email + "errada" | 400 | ✅ |

---

## 🔍 Checklist Final

- [ ] Compilação bem-sucedida (sem erros/warnings)
- [ ] Servidor iniciando sem exceções
- [ ] Endpoint `/api/auth/registrar` respondendo
- [ ] Cenário 1 (Registro bem-sucedido) testado
- [ ] Cenário 2 (Email duplicado) testado
- [ ] Cenário 3 (Email vazio) testado
- [ ] Cenário 4 (Senha vazia) testado
- [ ] Cenário 5 (Senha curta) testado
- [ ] Cenário 6 (Login após registro) testado
- [ ] Cenário 7 (Senha incorreta) testado
- [ ] Dados no banco verificados (SQL)
- [ ] Senha hasheada corretamente no banco
- [ ] Role padrão "Cliente" atribuído
- [ ] Swagger UI documentando endpoint
- [ ] Sem logs de erro no console
- [ ] Performance aceitável (< 1s)

---

## 📞 Troubleshooting

### Problema: "Email ou senha inválidos" ao tentar login

**Causa:** Usuário não foi criado, ou email/senha errados

**Solução:**
1. Verificar se Cenário 1 (Registro) funcionou
2. Verificar se email está correto
3. Verificar se senha está correta (case-sensitive)
4. Checar no banco: `SELECT * FROM AspNetUsers WHERE Email = 'seu-email@example.com'`

---

### Problema: "Email já cadastrado" quando deveria ser email único

**Causa:** Email foi registrado em teste anterior

**Solução:**
1. Usar email diferente em cada teste
2. Ou limpar o banco (DELETE FROM AspNetUsers)
3. Ou rodar em banco de dados de teste separado

---

### Problema: Erro 500 ao registrar

**Causa:** Erro inesperado no servidor

**Solução:**
1. Verificar logs do console da aplicação
2. Verificar se banco de dados está acessível
3. Verificar se migrations foram executadas
4. Rodar `dotnet ef database update` para aplicar migrations

---

## 🎯 Métricas de Sucesso

| Métrica | Meta |
|---------|------|
| Cenários testados | 7/7 (100%) |
| Taxa de sucesso | > 95% |
| Tempo de resposta | < 500ms |
| Erros compilação | 0 |
| Warnings compilação | 0 |
| Documentação | 100% métodos |

---

*Guia de Testes - PASSO 15*  
*Aula: Backend Avançado - NexusEcommerce*  
*Data: 13/04/2025*
