# PASSO 09: Implementar AutenticacaoService

## 📋 Objetivo

Implementar a classe `AutenticacaoService` que implementa a interface `IAutenticacaoService`, responsável por:
- **LoginAsync**: Validar credenciais, gerar tokens JWT + Refresh
- **RenovarTokenAsync**: Renovar access token usando refresh token (token rotation)
- **LogoutAsync**: Revogar refresh token (logout real)
- **ListarUsuariosAsync**: Listar clientes com paginação
- **AtribuirRoleAsync**: Atribuir roles a usuários (apenas admin)

## 🎯 O que será realizado?

Criar `src/NexusEcommerce.Usuario.Infrastructure/Services/AutenticacaoService.cs` com:

### 1. **Login com Credenciais**
```csharp
public async Task<LoginResponseDto> LoginAsync(
    string email, 
    string senha, 
    string? ipOrigem, 
    string? userAgent)
```
- Valida email + senha no ASP.NET Identity
- Busca Cliente por email
- Gera Access Token (TokenService)
- Gera Refresh Token (TokenService)
- Salva Refresh Token no banco
- Retorna LoginResponseDto

### 2. **Renovação de Token**
```csharp
public async Task<RefreshTokenResponseDto> RenovarTokenAsync(
    string refreshToken, 
    string identityId)
```
- Valida Refresh Token no banco (TokenService)
- Revoga Refresh Token antigo (TokenService) - token rotation
- Gera novo Access Token
- Gera novo Refresh Token
- Salva novo Refresh Token no banco
- Retorna RefreshTokenResponseDto

### 3. **Logout**
```csharp
public async Task LogoutAsync(
    string refreshToken, 
    string identityId)
```
- Revoga Refresh Token (TokenService)
- Logout é imediato no servidor
- Token não funciona mais

### 4. **Listar Usuários com Paginação**
```csharp
public async Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(
    int pagina, 
    int itensPorPagina)
```
- Consulta Clientes com Skip + Take
- Calcula total de registros
- Calcula total de páginas
- Retorna PaginacaoDto com usuários

### 5. **Atribuir Role a Usuário**
```csharp
public async Task AtribuirRoleAsync(
    Guid clienteId, 
    string novoRole)
```
- Busca Cliente por ID
- Valida novo role (enum)
- Atribui role (Cliente.AtribuirRole)
- Salva no banco

## 🔧 Dependências e Injeções

### Injeções Recebidas
```csharp
public class AutenticacaoService(
    UserManager<IdentityUser> userManager,      // ASP.NET Identity
    ApplicationDbContext context,                // EF Core DbContext
    IClienteService clienteService,             // Busca clientes
    ITokenService tokenService)                 // Gera tokens
    : IAutenticacaoService
```

### Bibliotecas Necessárias
```csharp
using Microsoft.AspNetCore.Identity;           // IdentityUser, UserManager
using Microsoft.EntityFrameworkCore;           // EF Core
using NexusEcommerce.Usuario.Application.DTOs; // DTOs
using NexusEcommerce.Usuario.Application.Interfaces; // Interfaces
using NexusEcommerce.Usuario.Domain.Enums;     // UserRole
using NexusEcommerce.Usuario.Domain.Entities;  // Cliente, RefreshToken
using NexusEcommerce.Usuario.Infrastructure.Data;
using NexusEcommerce.Usuario.Infrastructure.Entities;
using Mapster;                                 // Mapeamento
```

## 📊 Fluxo de Cada Método

### LoginAsync - Sequência

```
1. Valida email + senha no Identity
   ├── UserManager.FindByEmailAsync(email)
   └── SignInManager.CheckPasswordSignInAsync ou UserManager.CheckPasswordAsync
   
2. Se falhar: Lança DomainException("Email ou senha incorretos")

3. Se OK: Busca Cliente por email
   ├── ClienteService.ObterPorEmailAsync(email)
   └── Se não encontrar: Lança DomainException("Cliente não encontrado")

4. Gera Access Token
   ├── TokenService.GerarAccessToken(identityId, email, role)
   └── Retorna JWT string

5. Gera Refresh Token
   ├── TokenService.GerarRefreshToken()
   └── Retorna token aleatório

6. Cria entidade RefreshToken
   ├── new RefreshToken { ... }
   ├── Token = token aleatório
   ├── IdentityUserId = identityId
   ├── CriadoEm = DateTime.UtcNow
   ├── ExpiraEm = DateTime.UtcNow.AddDays(7)
   ├── IpOrigem = ipOrigem
   └── UserAgent = userAgent

7. Salva RefreshToken no banco
   ├── context.RefreshTokens.Add(refreshToken)
   └── SaveChangesAsync()

8. Retorna LoginResponseDto
   ├── AccessToken = JWT
   ├── RefreshToken = token aleatório
   ├── ExpiracaoAccessToken = DateTime.UtcNow.AddMinutes(60)
   ├── Usuario = cliente.NomeCompleto
   └── Role = cliente.Role.ToString()
```

### RenovarTokenAsync - Sequência

```
1. Valida Refresh Token no banco
   ├── TokenService.ValidarRefreshTokenAsync(refreshToken, identityId)
   └── Se false: Lança DomainException("Refresh token inválido")

2. Busca Cliente por IdentityId
   ├── ClienteService.ObterPorIdentityIdAsync(identityId)
   └── Se não encontrar: Lança DomainException("Cliente não encontrado")

3. Revoga Refresh Token ANTIGO (Token Rotation)
   ├── TokenService.RevogarRefreshTokenAsync(refreshToken, identityId)
   └── Token antigo nunca mais funciona

4. Gera novo Access Token
   ├── TokenService.GerarAccessToken(identityId, email, role)
   └── TTL: 60 minutos novamente

5. Gera novo Refresh Token
   ├── TokenService.GerarRefreshToken()
   └── 256 bits aleatórios

6. Cria novo RefreshToken no banco
   ├── new RefreshToken { ... }
   ├── Token = novo token
   ├── IdentityUserId = identityId
   ├── CriadoEm = DateTime.UtcNow
   └── ExpiraEm = DateTime.UtcNow.AddDays(7)

7. Salva novo RefreshToken
   ├── context.RefreshTokens.Add(novoRefreshToken)
   └── SaveChangesAsync()

8. Retorna RefreshTokenResponseDto
   ├── NovoAccessToken = novo JWT
   ├── NovoRefreshToken = novo token aleatório
   └── ExpiracaoAccessToken = DateTime.UtcNow.AddMinutes(60)
```

### LogoutAsync - Sequência

```
1. Valida RefreshToken (se necessário)
   └── Pode pular validação (assume que veio de cliente autenticado)

2. Revoga RefreshToken
   ├── TokenService.RevogarRefreshTokenAsync(refreshToken, identityId)
   └── Marca Revogado = true, RevogadoEm = UtcNow

3. Logout concluído
   └── Token nunca mais funciona

4. Cliente apaga tokens locais (localStorage, etc)
   └── Logout é imediato em ambos os lados
```

### ListarUsuariosAsync - Sequência

```
1. Lê configuração de paginação
   ├── pagina = página a retornar (1-based)
   ├── itensPorPagina = quantos por página
   └── Valida: pagina >= 1, itensPorPagina > 0

2. Consulta total de clientes
   ├── int totalRegistros = context.Clientes.CountAsync()
   └── Sem filtro: todos os clientes

3. Calcula total de páginas
   ├── int totalPaginas = (totalRegistros + itensPorPagina - 1) / itensPorPagina
   └── Ex: 25 registros, 10 por página = 3 páginas

4. Calcula Skip e Take
   ├── int skip = (pagina - 1) * itensPorPagina
   └── int take = itensPorPagina

5. Busca usuários para a página
   ├── var clientes = context.Clientes
   │   .Skip(skip)
   │   .Take(take)
   │   .ToListAsync()
   └── Retorna apenas registros da página

6. Mapeia para DTO
   ├── var usuariosDtos = clientes
   │   .Select(c => c.Adapt<UsuarioPaginadoDto>())
   │   .ToList()
   └── Transforma Cliente em UsuarioPaginadoDto

7. Retorna PaginacaoDto<UsuarioPaginadoDto>
   ├── Itens = usuariosDtos
   ├── PaginaAtual = pagina
   ├── TotalPaginas = totalPaginas
   ├── TotalRegistros = totalRegistros
   ├── TemProxima = pagina < totalPaginas
   └── TemAnterior = pagina > 1
```

### AtribuirRoleAsync - Sequência

```
1. Valida novoRole
   ├── bool isValidRole = Enum.TryParse<UserRole>(novoRole, out var role)
   └── Se false: Lança DomainException("Role inválido")

2. Busca Cliente por ID
   ├── var cliente = context.Clientes.FirstOrDefaultAsync(c => c.Id == clienteId)
   └── Se null: Lança DomainException("Cliente não encontrado")

3. Atribui novo Role (método de domínio)
   ├── cliente.AtribuirRole(role)
   └── Valida no domínio (não deixa atribuir role igual ao atual)

4. Marca entidade como modificada
   ├── context.Clientes.Update(cliente)
   └── Prepara EF para atualizar

5. Salva no banco
   ├── SaveChangesAsync()
   └── UPDATE Cliente SET Role = @role WHERE Id = @id
```

## 🛡️ Tratamento de Erros

### Exceções a Lançar

```csharp
// LoginAsync
throw new DomainException("Email ou senha incorretos");
throw new DomainException("Cliente não encontrado");

// RenovarTokenAsync
throw new DomainException("Refresh token inválido");
throw new DomainException("Cliente não encontrado");

// ListarUsuariosAsync
throw new ArgumentException("Página deve ser >= 1");
throw new ArgumentException("Itens por página deve ser > 0");

// AtribuirRoleAsync
throw new ArgumentException("Role inválido");
throw new DomainException("Cliente não encontrado");
```

## 📝 Configurações Necessárias

O AutenticacaoService depende de:
- ✅ UserManager (do Identity) - já existe no Program.cs
- ✅ ApplicationDbContext - já existe
- ✅ IClienteService - já registrado
- ✅ ITokenService - já registrado (PASSO 08)
- ⏳ IAutenticacaoService - precisa registrar em Program.cs (PASSO 14)

## ✅ Checklist de Implementação

- [ ] Criar arquivo AutenticacaoService.cs
- [ ] Constructor com injeção de 4 dependências
- [ ] Implementar LoginAsync(string email, string senha, string? ip, string? userAgent)
  - [ ] Validar credenciais
  - [ ] Buscar Cliente
  - [ ] Gerar AccessToken
  - [ ] Gerar RefreshToken
  - [ ] Salvar RefreshToken no banco
  - [ ] Retornar LoginResponseDto
- [ ] Implementar RenovarTokenAsync(string refreshToken, string identityId)
  - [ ] Validar RefreshToken
  - [ ] Buscar Cliente
  - [ ] Revogar RefreshToken antigo (TOKEN ROTATION)
  - [ ] Gerar novo AccessToken
  - [ ] Gerar novo RefreshToken
  - [ ] Salvar novo RefreshToken
  - [ ] Retornar RefreshTokenResponseDto
- [ ] Implementar LogoutAsync(string refreshToken, string identityId)
  - [ ] Revogar RefreshToken
- [ ] Implementar ListarUsuariosAsync(int pagina, int itensPorPagina)
  - [ ] Contar total
  - [ ] Calcular paginação
  - [ ] Buscar registros
  - [ ] Mapear para DTO
  - [ ] Retornar PaginacaoDto
- [ ] Implementar AtribuirRoleAsync(Guid clienteId, string novoRole)
  - [ ] Validar role
  - [ ] Buscar Cliente
  - [ ] Atribuir role
  - [ ] Salvar
- [ ] Adicionar comentários linha a linha em português
- [ ] Executar run_build()
- [ ] Prosseguir para PASSO 10

## 🔄 Sequência de Implementação

```
PASSO 08 ✅ (TokenService Implementation)
    ↓
PASSO 09 🔄 (AutenticacaoService Implementation) ← AGORA
    ↓
PASSO 10 (RefreshTokenConfiguration)
    ↓
PASSO 11 (ClienteConfiguration)
    ↓
PASSO 12+ (AuthController, etc)
```

## 📚 Referências

- `IAutenticacaoService.cs` - Interface criada no PASSO 06
- `ITokenService.cs` - Interface criada no PASSO 05
- `IClienteService.cs` - Interface modificada no PASSO 07
- `TokenService.cs` - Implementação criada no PASSO 08
- `AutenticacaoDtos.cs` - DTOs criadas no PASSO 04

---

**Status**: Pronto para implementação  
**Bloqueadores**: Nenhum  
**Próximo Passo**: Criar arquivo AutenticacaoService.cs e implementar 5 métodos
