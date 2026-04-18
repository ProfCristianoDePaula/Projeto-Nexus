# 📋 PASSO 4: Criar DTOs de Autenticação

## 🎯 Objetivo

Criar **Data Transfer Objects (DTOs)** que serão usados para transferir dados entre o servidor e o cliente em respostas de autenticação.

DTOs são **estruturas de dados simples** sem lógica de negócio, usadas apenas para serialização/desserialização JSON.

---

## 📂 Arquivo a Criar

```
src/
└── NexusEcommerce.Usuario.Application/
    └── DTOs/
        └── AutenticacaoDtos.cs  ✅ CRIAR
```

---

## 📚 Conceito: O que é um DTO?

### DTO vs Entity

```csharp
// ❌ ERRADO: Enviar Entity diretamente
[HttpGet("usuarios/{id}")]
public async Task<Cliente> ObterUsuario(Guid id)
{
    var cliente = await dbContext.Clientes.FindAsync(id);
    return cliente;  // ❌ Expõe dados internos!
}

// JSON retornado expõe TUDO:
{
  "id": "123",
  "identityId": "user-456",
  "nomeCompleto": "João",
  "cpf": "123.456.789-00",  // ❌ CPF completo exposto!
  "email": "joao@example.com",
  "role": 0,
  "cep": "01234-567",
  "logradouro": "Rua ABC",  // ❌ Endereço completo!
  // ... mais dados privados
}

// ✅ CORRETO: Usar DTO
[HttpGet("usuarios/{id}")]
public async Task<UsuarioDto> ObterUsuario(Guid id)
{
    var cliente = await dbContext.Clientes.FindAsync(id);
    return new UsuarioDto(
        cliente.NomeCompleto,
        cliente.Email
    );  // ✅ Apenas dados que devemos expor
}

// JSON retornado expõe APENAS o necessário:
{
  "nomeCompleto": "João",
  "email": "joao@example.com"
}
```

### Benefícios do DTO

| Benefício | Explicação |
|-----------|-----------|
| **Segurança** | Não expõe dados privados (senhas, IDs internos, etc) |
| **Flexibilidade** | Podemos mudar a Entity sem quebrar a API |
| **Contrato** | Define claramente qual é a resposta esperada |
| **Performance** | Transferimos apenas dados necessários |
| **Desacoplamento** | Camada de apresentação não depende de Entity |

---

## 🔍 DTOs a Serem Criados

### 1. LoginResponseDto
**Resposta após login bem-sucedido**

```csharp
public record LoginResponseDto(
    string AccessToken,           // JWT que autoriza requisições
    string RefreshToken,          // Token para renovar access token
    DateTime ExpiracaoAccessToken, // Quando o access token expira
    string Usuario,               // Nome do usuário
    string Role);                 // Papel do usuário (Cliente, Moderador, Admin)
```

### 2. RefreshTokenResponseDto
**Resposta após renovação de token**

```csharp
public record RefreshTokenResponseDto(
    string NovoAccessToken,       // Novo JWT
    string NovoRefreshToken,      // Novo refresh token
    DateTime ExpiracaoAccessToken); // Quando expira
```

### 3. UsuarioPaginadoDto
**Usuário em listagem paginada**

```csharp
public record UsuarioPaginadoDto(
    Guid Id,                      // ID do cliente
    string NomeCompleto,          // Nome completo
    string Email,                 // Email
    string Cpf,                   // CPF formatado
    string Role,                  // Papel (string para fácil leitura)
    DateTime CriadoEm);           // Quando foi criado
```

### 4. PaginacaoDto<T>
**Resposta genérica paginada**

```csharp
public record PaginacaoDto<T>(
    IEnumerable<T> Itens,         // Items da página atual
    int PaginaAtual,              // Qual página estamos
    int TotalPaginas,             // Quantas páginas no total
    int TotalRegistros,           // Quantos registros no total
    bool TemProxima,              // Existe próxima página?
    bool TemAnterior);            // Existe página anterior?
```

---

## 💡 Fluxo de Uso dos DTOs

### Fluxo 1: Login
```csharp
// Cliente envia
POST /api/auth/login
{
  "email": "joao@example.com",
  "senha": "Senha123!"
}

// Servidor processa
→ Valida email/senha no Identity
→ Gera access token e refresh token
→ Cria resposta LoginResponseDto

// Servidor retorna
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
  "expiracaoAccessToken": "2025-04-13T16:45:00Z",
  "usuario": "João Silva",
  "role": "Cliente"
}
```

### Fluxo 2: Refresh Token
```csharp
// Cliente envia (com access token expirado)
POST /api/auth/refresh-token
Authorization: Bearer <access-token-expirado>
{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
}

// Servidor processa
→ Valida refresh token no banco
→ Gera novo access token
→ Gera novo refresh token
→ Cria resposta RefreshTokenResponseDto

// Servidor retorna
{
  "novoAccessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "novoRefreshToken": "a9B8c7D6e5F4g3H2i1J0k9L8m7N6o5P...",
  "expiracaoAccessToken": "2025-04-13T17:45:00Z"
}
```

### Fluxo 3: Listar Usuários (com Paginação)
```csharp
// Cliente envia
GET /api/auth/usuarios?pagina=1&itensPorPagina=10
Authorization: Bearer <access-token>

// Servidor processa
→ Valida autorização (apenas admin/moderador)
→ Busca página 1 com 10 itens
→ Converte cada Cliente em UsuarioPaginadoDto
→ Calcula paginação (total páginas, tem próxima?, etc)
→ Cria resposta PaginacaoDto<UsuarioPaginadoDto>

// Servidor retorna
{
  "itens": [
    {
      "id": "550e8400-e29b-41d4-a716-446655440000",
      "nomeCompleto": "João Silva",
      "email": "joao@example.com",
      "cpf": "123.456.789-00",
      "role": "Cliente",
      "criadoEm": "2025-04-10T10:30:00Z"
    },
    // ... mais usuários
  ],
  "paginaAtual": 1,
  "totalPaginas": 5,
  "totalRegistros": 47,
  "temProxima": true,
  "temAnterior": false
}
```

---

## 🎓 Por que usar `record` em vez de `class`?

### `record` (C# 9+)
```csharp
// Simples, imutável e com Equals/GetHashCode gerados
public record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiracaoAccessToken,
    string Usuario,
    string Role
);

// Automaticamente:
// ✅ Gerado construtor com todos os parâmetros
// ✅ Gerado Equals() para comparação de valores
// ✅ Gerado GetHashCode()
// ✅ Gerado ToString()
// ✅ Propriedades são imutáveis por padrão
```

### `class` (forma antiga)
```csharp
// Muito mais código para o mesmo resultado
public class LoginResponseDto
{
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public DateTime ExpiracaoAccessToken { get; set; }
    public string Usuario { get; set; }
    public string Role { get; set; }
    
    // Construtor
    public LoginResponseDto(string accessToken, string refreshToken, DateTime expiracaoAccessToken, string usuario, string role)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        ExpiracaoAccessToken = expiracaoAccessToken;
        Usuario = usuario;
        Role = role;
    }
    
    // Equals, GetHashCode, ToString...
}
```

**Conclusão**: `record` é mais limpo, moderno e ideal para DTOs.

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `AutenticacaoDtos.cs` criado no caminho correto
- ✅ 4 records implementados corretamente
- ✅ Tipos de dados apropriados
- ✅ Código bem comentado
- ✅ Compila sem erros

---

## 🔗 Próximos Passos

Após este passo, iremos para o **PASSO 5: Criar Interfaces de Serviço** (`ITokenService` e `IAutenticacaoService`).

Essas interfaces definirão os contratos que os serviços devem implementar.

