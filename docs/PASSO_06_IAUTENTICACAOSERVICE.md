# 📋 PASSO 6: Criar Interface IAutenticacaoService (Lógica de Autenticação)

## 🎯 Objetivo

Criar uma interface que define as operações de negócio de autenticação:
- ✅ Login (email + senha → tokens)
- ✅ Renovar Access Token (refresh-token → novo access token)
- ✅ Logout (revogar refresh token)
- ✅ Listar Usuários (com paginação)
- ✅ Atribuir Roles (promover/rebaixar usuários)

---

## 📂 Arquivo a Criar

```
src/
└── NexusEcommerce.Usuario.Application/
    └── Interfaces/
        └── IAutenticacaoService.cs  ✅ CRIAR
```

---

## 📚 Conceito: Diferença entre ITokenService e IAutenticacaoService

### ITokenService (PASSO 05)
**O que faz:** Operações de **baixo nível** com tokens
- Gera JWT
- Gera refresh token aleatório
- Valida refresh token
- Revoga refresh token

**Não sabe:** Quem é o usuário, qual é o email, qual é o role

**Exemplo:** "Gera um JWT genérico com dados X"

### IAutenticacaoService (PASSO 06)
**O que faz:** Operações de **negócio** usando tokens
- Autentica usuário (email + senha)
- Renova token de usuário específico
- Faz logout de usuário específico
- Lista usuários cadastrados
- Atribui roles a usuários

**Sabe:** Quem é o usuário, valida credenciais, consulta banco

**Exemplo:** "Autentica João, valida a senha dele, gera tokens, salva no banco"

### Analogia
```
ITokenService: Operário que fabrica chaves
IAutenticacaoService: Gerente que decide qual chave dar para quem
```

---

## 🔍 Métodos da Interface IAutenticacaoService

### 1. LoginAsync()

```csharp
Task<LoginResponseDto> LoginAsync(
    string email, 
    string senha, 
    string? ipOrigem = null, 
    string? userAgent = null);
```

**O que faz:**
- Valida email + senha usando ASP.NET Core Identity
- Busca o cliente associado
- Gera access token + refresh token
- Salva refresh token no banco
- Retorna dados de login

**Parâmetros:**
- `email` - Email do usuário
- `senha` - Senha em texto claro
- `ipOrigem` - IP da requisição (opcional, para auditoria)
- `userAgent` - Navegador/dispositivo (opcional, para auditoria)

**Retorno:**
- `LoginResponseDto` com:
  - AccessToken
  - RefreshToken
  - ExpiracaoAccessToken
  - Usuario (nome)
  - Role

**Fluxo:**
```
1. Busca usuário no Identity por email
2. Valida senha com UserManager.CheckPasswordAsync()
3. Se inválido → lança ArgumentException
4. Busca Cliente associado ao IdentityId
5. Gera AccessToken usando ITokenService
6. Gera RefreshToken usando ITokenService
7. Salva RefreshToken no banco
8. Retorna LoginResponseDto
```

**Erros:**
- Email ou senha inválidos → `ArgumentException`

---

### 2. RenovarTokenAsync()

```csharp
Task<RefreshTokenResponseDto> RenovarTokenAsync(
    string refreshToken, 
    string identityId);
```

**O que faz:**
- Valida refresh token no banco
- Revoga o refresh token antigo
- Gera novo access token
- Gera novo refresh token
- Salva novo refresh token no banco
- Retorna novos tokens

**Parâmetros:**
- `refreshToken` - O refresh token atual
- `identityId` - ID do usuário

**Retorno:**
- `RefreshTokenResponseDto` com:
  - NovoAccessToken
  - NovoRefreshToken
  - ExpiracaoAccessToken

**Fluxo:**
```
1. Valida refresh token no banco (ValidarRefreshTokenAsync)
2. Se inválido → lança ArgumentException
3. Busca usuário Identity
4. Busca Cliente para pegar role
5. Revoga refresh token antigo (RevogarRefreshTokenAsync)
6. Gera novo AccessToken
7. Gera novo RefreshToken
8. Salva novo RefreshToken no banco
9. Retorna RefreshTokenResponseDto
```

**Erros:**
- Refresh token inválido/expirado → `ArgumentException`
- Usuário não encontrado → `ArgumentException`

---

### 3. LogoutAsync()

```csharp
Task LogoutAsync(string refreshToken, string identityId);
```

**O que faz:**
- Revoga o refresh token (invalida a sessão)
- Usuário precisa fazer login novamente

**Parâmetros:**
- `refreshToken` - O refresh token a revogar
- `identityId` - ID do usuário

**Retorno:**
- Task (void assincronamente)

**Fluxo:**
```
1. Chama RevogarRefreshTokenAsync(refreshToken, identityId)
2. Marca token como revogado no banco
3. Usuário está logged out
```

**Efeito:**
- Próximas tentativas de usar o refresh token falham
- Cliente precisa fazer login novamente
- ✅ Logout real e imediato!

---

### 4. ListarUsuariosAsync()

```csharp
Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(
    int pagina = 1, 
    int itensPorPagina = 10);
```

**O que faz:**
- Lista usuários cadastrados com paginação
- Retorna dados públicos apenas (sem senhas, etc)
- Incluindo: ID, nome, email, CPF, role, data de criação

**Parâmetros:**
- `pagina` - Número da página (padrão: 1)
- `itensPorPagina` - Itens por página (padrão: 10, máximo: 100)

**Retorno:**
- `PaginacaoDto<UsuarioPaginadoDto>` com:
  - Itens (array de usuários)
  - PaginaAtual
  - TotalPaginas
  - TotalRegistros
  - TemProxima
  - TemAnterior

**Fluxo:**
```
1. Valida parâmetros (pagina >= 1, itensPorPagina entre 1-100)
2. Conta total de usuários no banco
3. Busca página específica (skip/take)
4. Calcula informações de paginação
5. Retorna PaginacaoDto
```

**Exemplo de resposta:**
```json
{
  "itens": [
    {"id": "...", "nomeCompleto": "João", "email": "joao@example.com", ...},
    {"id": "...", "nomeCompleto": "Maria", "email": "maria@example.com", ...}
  ],
  "paginaAtual": 1,
  "totalPaginas": 5,
  "totalRegistros": 47,
  "temProxima": true,
  "temAnterior": false
}
```

---

### 5. AtribuirRoleAsync()

```csharp
Task AtribuirRoleAsync(Guid clienteId, string novoRole);
```

**O que faz:**
- Valida o novo role
- Busca cliente no banco
- Chama método do domínio (Cliente.AtribuirRole())
- Salva alteração no banco

**Parâmetros:**
- `clienteId` - ID do cliente a promover/rebaixar
- `novoRole` - Novo role como string ("Cliente", "Moderador", "Administrador")

**Retorno:**
- Task (void assincronamente)

**Fluxo:**
```
1. Valida se novoRole é um valor válido do enum UserRole
2. Busca cliente no banco
3. Chama cliente.AtribuirRole(roleEnum)
4. Salva alteração no banco
```

**Erros:**
- Role inválido → `ArgumentException`
- Cliente não encontrado → `ArgumentException`
- Cliente já possui este role → `DomainException` (do domínio)

**Segurança:**
- Só admin pode chamar este método (validado no controller)
- Validação também no domínio (Cliente.AtribuirRole())
- Duas camadas de proteção

---

## 💡 Fluxo Completo de Uso

### Login:
```
1. POST /api/auth/login { email, senha }
2. Controller chama: service.LoginAsync(email, senha, ip, userAgent)
3. Service retorna: LoginResponseDto
4. Controller retorna ao cliente
```

### Refresh:
```
1. POST /api/auth/refresh-token { refreshToken }
2. Controller chama: service.RenovarTokenAsync(refreshToken, identityId)
3. Service retorna: RefreshTokenResponseDto
4. Controller retorna ao cliente
```

### Logout:
```
1. POST /api/auth/logout { refreshToken }
2. Controller chama: service.LogoutAsync(refreshToken, identityId)
3. Service marca token como revogado
4. Controller retorna sucesso
```

### Listar Usuários:
```
1. GET /api/auth/usuarios?pagina=1&itensPorPagina=10
2. Controller valida autorização (apenas admin/moderador)
3. Controller chama: service.ListarUsuariosAsync(1, 10)
4. Service retorna: PaginacaoDto<UsuarioPaginadoDto>
5. Controller retorna ao cliente
```

### Atribuir Role:
```
1. PUT /api/auth/usuarios/{id}/role { novoRole }
2. Controller valida autorização (apenas admin)
3. Controller chama: service.AtribuirRoleAsync(id, novoRole)
4. Service atualiza role no banco
5. Controller retorna sucesso
```

---

## ✅ Resultado Esperado

Após este passo, teremos uma interface clara que define:
- 5 métodos para operações de autenticação
- Tipos de retorno bem definidos (DTOs)
- Tratamento de erros apropriado

```csharp
public interface IAutenticacaoService
{
    Task<LoginResponseDto> LoginAsync(string email, string senha, string? ipOrigem = null, string? userAgent = null);
    Task<RefreshTokenResponseDto> RenovarTokenAsync(string refreshToken, string identityId);
    Task LogoutAsync(string refreshToken, string identityId);
    Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(int pagina = 1, int itensPorPagina = 10);
    Task AtribuirRoleAsync(Guid clienteId, string novoRole);
}
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `IAutenticacaoService.cs` criado no caminho correto
- ✅ 5 métodos definidos
- ✅ Comentários explicando cada método
- ✅ Compila sem erros
- ✅ Interface bem documentada

---

## 🔗 Próximos Passos

Após este passo, iremos para:

**PASSO 7: Modificar IClienteService** - Adicionar métodos auxiliares (ObterPorIdentityId, ObterPorEmail)

