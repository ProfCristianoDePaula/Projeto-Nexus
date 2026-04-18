# 🎓 NexusEcommerce.Usuario - AULA 02: Autenticação Avançada & Autorização

## 📌 Objetivos da Aula 02

1. ✅ Implementar **Logout** (invalidação de tokens)
2. ✅ Implementar **Refresh Token** (renovação de acesso)
3. ✅ Implementar **Atribuição de Roles** (controle de acesso)
4. ✅ Implementar **Endpoint de Listagem de Usuários** (com paginação)
5. ✅ Melhorar segurança e boas práticas

---

## 📂 Estrutura de Arquivos a Criar/Modificar

```
src/
├── NexusEcommerce.Usuario.API/
│   ├── Controllers/
│   │   ├── ClientesController.cs (MODIFICAR)
│   │   ├── AuthController.cs (CRIAR)
│   │   └── ContaController.cs (MODIFICAR)
│   ├── Models/
│   │   ├── InputModels.cs (MODIFICAR)
│   │   └── RefreshTokenRequest.cs (CRIAR)
│   └── Program.cs (MODIFICAR)
│
├── NexusEcommerce.Usuario.Application/
│   ├── DTOs/
│   │   ├── ClienteDtos.cs (MODIFICAR)
│   │   ├── UsuarioPaginadoDto.cs (CRIAR)
│   │   └── AutenticacaoDtos.cs (CRIAR)
│   ├── Interfaces/
│   │   ├── IClienteService.cs (MODIFICAR)
│   │   ├── IAutenticacaoService.cs (CRIAR)
│   │   └── ITokenService.cs (CRIAR)
│   └── Services/
│       └── TokenService.cs (CRIAR)
│
├── NexusEcommerce.Usuario.Infrastructure/
│   ├── Data/
│   │   ├── ApplicationDbContext.cs (MODIFICAR)
│   │   └── Configurations/
│   │       ├── ClienteConfiguration.cs (MODIFICAR)
│   │       └── RefreshTokenConfiguration.cs (CRIAR)
│   ├── Services/
│   │   ├── ClienteService.cs (MODIFICAR)
│   │   └── AutenticacaoService.cs (CRIAR)
│   └── Entities/
│       └── RefreshToken.cs (CRIAR)
│
└── NexusEcommerce.Usuario.Domain/
    ├── Entities/
    │   └── Cliente.cs (MODIFICAR - adicionar Roles)
    ├── Enums/
    │   └── UserRole.cs (CRIAR)
    └── ValueObjects/
        └── TokenJwt.cs (CRIAR - opcional)
```

---

## 🔑 PASSO 1: Definir Enums de Roles

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Domain/Enums/UserRole.cs`

**O que é:** Enum que define os papéis (roles) que um usuário pode ter no sistema.

```csharp
namespace NexusEcommerce.Usuario.Domain.Enums;

/// <summary>
/// Define os papéis (roles) disponíveis no sistema Nexus Ecommerce
/// </summary>
public enum UserRole
{
    /// <summary>Cliente padrão da plataforma</summary>
    Cliente = 0,

    /// <summary>Gerenciador de conteúdo e suporte</summary>
    Moderador = 1,

    /// <summary>Administrador do sistema</summary>
    Administrador = 2
}
```

**Por que:** Centralizamos a definição de papéis em um único lugar, evitando strings mágicas no código.

---

## 🔑 PASSO 2: Criar Entity RefreshToken

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Infrastructure/Entities/RefreshToken.cs`

**O que é:** Entidade que armazena refresh tokens no banco de dados para invalidação segura.

```csharp
namespace NexusEcommerce.Usuario.Infrastructure.Entities;

/// <summary>
/// Representa um token de atualização (refresh token) armazenado no banco
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>Referência ao usuário Identity do ASP.NET Core</summary>
    public string IdentityUserId { get; set; } = string.Empty;
    
    /// <summary>Token criptografado/hash</summary>
    public string Token { get; set; } = string.Empty;
    
    /// <summary>Quando o token foi criado</summary>
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    
    /// <summary>Quando o token expira</summary>
    public DateTime ExpiraEm { get; set; }
    
    /// <summary>Se foi revogado (logout)</summary>
    public bool Revogado { get; set; }
    
    /// <summary>Quando foi revogado</summary>
    public DateTime? RevogadoEm { get; set; }
    
    /// <summary>Endereço IP de origem (auditoria)</summary>
    public string? IpOrigem { get; set; }
    
    /// <summary>User Agent (auditoria)</summary>
    public string? UserAgent { get; set; }
}
```

**Por que:**
- Permite logout real (revogar tokens)
- Auditoria de segurança
- Controle de múltiplas sessões
- Melhor que apenas TTL

---

## 🔑 PASSO 3: Modificar Entidade Cliente para Incluir Roles

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Domain/Entities/Cliente.cs`

**O que fazer:** Adicionar propriedades de role à entidade Cliente.

```csharp
// Adicione ao arquivo existente, logo após a propriedade Email:

    public UserRole Role { get; private set; } = UserRole.Cliente; // Padrão: Cliente
    
    /// <summary>
    /// Método para atribuir role a um usuário (apenas Admin)
    /// </summary>
    public void AtribuirRole(UserRole novaRole)
    {
        if (novaRole == Role)
            throw new DomainException($"O usuário já possui o role {novaRole}");
        
        Role = novaRole;
    }
```

**Imports necessários:**
```csharp
using NexusEcommerce.Usuario.Domain.Enums;
```

---

## 🔑 PASSO 4: Criar DTOs de Autenticação

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Application/DTOs/AutenticacaoDtos.cs`

**O que é:** DTOs para respostas de autenticação.

```csharp
namespace NexusEcommerce.Usuario.Application.DTOs;

/// <summary>
/// Resposta retornada após login bem-sucedido
/// </summary>
public record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiracaoAccessToken,
    string Usuario,
    string Role);

/// <summary>
/// Resposta de refresh token
/// </summary>
public record RefreshTokenResponseDto(
    string NovoAccessToken,
    string NovoRefreshToken,
    DateTime ExpiracaoAccessToken);

/// <summary>
/// Usuário para listagem com paginação
/// </summary>
public record UsuarioPaginadoDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string Cpf,
    string Role,
    DateTime CriadoEm);

/// <summary>
/// Resposta paginada de usuários
/// </summary>
public record PaginacaoDto<T>(
    IEnumerable<T> Itens,
    int PaginaAtual,
    int TotalPaginas,
    int TotalRegistros,
    bool TemProxima,
    bool TemAnterior);
```

---

## 🔑 PASSO 5: Criar Interface ITokenService

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Application/Interfaces/ITokenService.cs`

**O que é:** Interface que define as operações de geração e validação de tokens.

```csharp
using NexusEcommerce.Usuario.Domain.Enums;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// Interface para geração e validação de tokens JWT
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Gera um novo access token JWT
    /// </summary>
    /// <param name="identityId">ID do usuário no Identity</param>
    /// <param name="email">Email do usuário</param>
    /// <param name="role">Papel do usuário</param>
    /// <returns>Token JWT</returns>
    string GerarAccessToken(string identityId, string email, UserRole role);
    
    /// <summary>
    /// Gera um novo refresh token aleatório
    /// </summary>
    /// <returns>Refresh token (aleatório e seguro)</returns>
    string GerarRefreshToken();
    
    /// <summary>
    /// Valida um refresh token
    /// </summary>
    /// <param name="token">Token a validar</param>
    /// <returns>Verdadeiro se válido</returns>
    Task<bool> ValidarRefreshTokenAsync(string token, string identityId);
    
    /// <summary>
    /// Revoga um refresh token (logout)
    /// </summary>
    /// <param name="token">Token a revogar</param>
    /// <param name="identityId">ID do usuário</param>
    Task RevogarRefreshTokenAsync(string token, string identityId);
}
```

---

## 🔑 PASSO 6: Criar Interface IAutenticacaoService

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Application/Interfaces/IAutenticacaoService.cs`

**O que é:** Interface que define as operações de autenticação.

```csharp
using NexusEcommerce.Usuario.Application.DTOs;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// Interface para serviços de autenticação
/// </summary>
public interface IAutenticacaoService
{
    /// <summary>
    /// Realiza login do usuário (email e senha)
    /// </summary>
    /// <param name="email">Email do usuário</param>
    /// <param name="senha">Senha do usuário</param>
    /// <param name="ipOrigem">IP da requisição</param>
    /// <param name="userAgent">User Agent do navegador</param>
    /// <returns>Dados de login com tokens</returns>
    Task<LoginResponseDto> LoginAsync(
        string email, 
        string senha, 
        string? ipOrigem = null, 
        string? userAgent = null);
    
    /// <summary>
    /// Renova o access token usando refresh token
    /// </summary>
    /// <param name="refreshToken">Refresh token válido</param>
    /// <param name="identityId">ID do usuário</param>
    /// <returns>Novo par de tokens</returns>
    Task<RefreshTokenResponseDto> RenovarTokenAsync(
        string refreshToken, 
        string identityId);
    
    /// <summary>
    /// Realiza logout do usuário
    /// </summary>
    /// <param name="refreshToken">Refresh token a revogar</param>
    /// <param name="identityId">ID do usuário</param>
    Task LogoutAsync(string refreshToken, string identityId);
    
    /// <summary>
    /// Obtém lista paginada de usuários
    /// </summary>
    /// <param name="pagina">Número da página (começando em 1)</param>
    /// <param name="itensPorPagina">Quantidade de itens por página</param>
    /// <returns>Lista paginada de usuários</returns>
    Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(
        int pagina = 1, 
        int itensPorPagina = 10);
    
    /// <summary>
    /// Atribui um role (papel) a um usuário
    /// </summary>
    /// <param name="clienteId">ID do cliente</param>
    /// <param name="novoRole">Novo role</param>
    Task AtribuirRoleAsync(Guid clienteId, string novoRole);
}
```

---

## 🔑 PASSO 7: Modificar IClienteService

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Application/Interfaces/IClienteService.cs`

**O que fazer:** Adicionar métodos para atualizar role.

```csharp
// Adicione ao final da interface existente:

    /// <summary>
    /// Obtém um cliente pelo ID do usuário Identity
    /// </summary>
    Task<ClienteResponseDto?> ObterPorIdentityIdAsync(string identityId);
    
    /// <summary>
    /// Obtém um cliente pelo email
    /// </summary>
    Task<ClienteResponseDto?> ObterPorEmailAsync(string email);
```

---

## 🔑 PASSO 8: Implementar TokenService

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Application/Services/TokenService.cs`

**O que é:** Serviço que gera e valida JWT e Refresh Tokens.

```csharp
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Enums;
using NexusEcommerce.Usuario.Infrastructure.Data;
using NexusEcommerce.Usuario.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace NexusEcommerce.Usuario.Application.Services;

/// <summary>
/// Implementação do serviço de tokens JWT e Refresh Tokens
/// </summary>
public class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;

    public TokenService(IConfiguration configuration, ApplicationDbContext context)
    {
        _configuration = configuration;
        _context = context;
    }

    public string GerarAccessToken(string identityId, string email, UserRole role)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var secret = jwtSection["Secret"];
        var issuer = jwtSection["Issuer"];
        var audience = jwtSection["Audience"];
        var minutosExpiracao = int.Parse(jwtSection["MinutosExpiracao"] ?? "60");

        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("JWT Secret não configurado no appsettings.json");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, identityId),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, role.ToString()),
            new("role_value", ((int)role).ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(minutosExpiracao),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GerarRefreshToken()
    {
        // Gerar 32 bytes aleatórios e converter para Base64
        var randomNumber = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }
    }

    public async Task<bool> ValidarRefreshTokenAsync(string token, string identityId)
    {
        var refreshToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => 
                rt.Token == token && 
                rt.IdentityUserId == identityId &&
                !rt.Revogado &&
                rt.ExpiraEm > DateTime.UtcNow);

        return refreshToken != null;
    }

    public async Task RevogarRefreshTokenAsync(string token, string identityId)
    {
        var refreshToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => 
                rt.Token == token && 
                rt.IdentityUserId == identityId);

        if (refreshToken != null)
        {
            refreshToken.Revogado = true;
            refreshToken.RevogadoEm = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}
```

---

## 🔑 PASSO 9: Implementar AutenticacaoService

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Infrastructure/Services/AutenticacaoService.cs`

**O que é:** Serviço com lógica de autenticação, login, logout e listagem de usuários.

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Enums;
using NexusEcommerce.Usuario.Infrastructure.Data;
using NexusEcommerce.Usuario.Infrastructure.Entities;

namespace NexusEcommerce.Usuario.Infrastructure.Services;

/// <summary>
/// Implementação do serviço de autenticação
/// </summary>
public class AutenticacaoService : IAutenticacaoService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ITokenService _tokenService;

    public AutenticacaoService(
        UserManager<IdentityUser> userManager,
        ApplicationDbContext context,
        ITokenService tokenService)
    {
        _userManager = userManager;
        _context = context;
        _tokenService = tokenService;
    }

    public async Task<LoginResponseDto> LoginAsync(
        string email,
        string senha,
        string? ipOrigem = null,
        string? userAgent = null)
    {
        // 1. Validar email e senha com UserManager
        var identityUser = await _userManager.FindByEmailAsync(email);
        
        if (identityUser == null || !await _userManager.CheckPasswordAsync(identityUser, senha))
            throw new ArgumentException("Email ou senha inválidos.");

        // 2. Buscar cliente associado
        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.IdentityId == identityUser.Id);

        if (cliente == null)
            throw new ArgumentException("Perfil do cliente não encontrado.");

        // 3. Gerar tokens
        var accessToken = _tokenService.GerarAccessToken(
            identityUser.Id,
            email,
            cliente.Role);

        var refreshToken = _tokenService.GerarRefreshToken();
        
        // 4. Salvar refresh token no banco
        var minutosExpiracao = 7 * 24 * 60; // 7 dias
        var novoRefreshToken = new RefreshToken
        {
            IdentityUserId = identityUser.Id,
            Token = refreshToken,
            ExpiraEm = DateTime.UtcNow.AddMinutes(minutosExpiracao),
            IpOrigem = ipOrigem,
            UserAgent = userAgent
        };

        _context.RefreshTokens.Add(novoRefreshToken);
        await _context.SaveChangesAsync();

        var minutosAccessToken = int.Parse(
            System.Configuration.ConfigurationManager.AppSettings["JwtMinutosExpiracao"] ?? "60");

        return new LoginResponseDto(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiracaoAccessToken: DateTime.UtcNow.AddMinutes(minutosAccessToken),
            Usuario: cliente.NomeCompleto,
            Role: cliente.Role.ToString());
    }

    public async Task<RefreshTokenResponseDto> RenovarTokenAsync(
        string refreshToken,
        string identityId)
    {
        // 1. Validar refresh token
        var valido = await _tokenService.ValidarRefreshTokenAsync(refreshToken, identityId);
        if (!valido)
            throw new ArgumentException("Refresh token inválido ou expirado.");

        // 2. Buscar usuário Identity
        var identityUser = await _userManager.FindByIdAsync(identityId);
        if (identityUser == null)
            throw new ArgumentException("Usuário não encontrado.");

        // 3. Buscar cliente para pegar role
        var cliente = await _context.Clientes
            .FirstOrDefaultAsync(c => c.IdentityId == identityId);

        if (cliente == null)
            throw new ArgumentException("Perfil do cliente não encontrado.");

        // 4. Gerar novos tokens
        var novoAccessToken = _tokenService.GerarAccessToken(
            identityId,
            identityUser.Email!,
            cliente.Role);

        var novoRefreshToken = _tokenService.GerarRefreshToken();

        // 5. Revogar antigo e salvar novo refresh token
        await _tokenService.RevogarRefreshTokenAsync(refreshToken, identityId);

        var minutosExpiracao = 7 * 24 * 60;
        var tokenRecord = new RefreshToken
        {
            IdentityUserId = identityId,
            Token = novoRefreshToken,
            ExpiraEm = DateTime.UtcNow.AddMinutes(minutosExpiracao)
        };

        _context.RefreshTokens.Add(tokenRecord);
        await _context.SaveChangesAsync();

        var minutosAccessToken = int.Parse(
            System.Configuration.ConfigurationManager.AppSettings["JwtMinutosExpiracao"] ?? "60");

        return new RefreshTokenResponseDto(
            NovoAccessToken: novoAccessToken,
            NovoRefreshToken: novoRefreshToken,
            ExpiracaoAccessToken: DateTime.UtcNow.AddMinutes(minutosAccessToken));
    }

    public async Task LogoutAsync(string refreshToken, string identityId)
    {
        await _tokenService.RevogarRefreshTokenAsync(refreshToken, identityId);
    }

    public async Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(
        int pagina = 1,
        int itensPorPagina = 10)
    {
        // Validações
        if (pagina < 1) pagina = 1;
        if (itensPorPagina < 1 || itensPorPagina > 100) itensPorPagina = 10;

        // 1. Contar total de usuários
        var totalRegistros = await _context.Clientes.CountAsync();

        // 2. Buscar página com skip/take
        var usuarios = await _context.Clientes
            .OrderByDescending(c => c.Id)
            .Skip((pagina - 1) * itensPorPagina)
            .Take(itensPorPagina)
            .Select(c => new UsuarioPaginadoDto(
                Id: c.Id,
                NomeCompleto: c.NomeCompleto,
                Email: c.Email,
                Cpf: c.Cpf.Numero,
                Role: c.Role.ToString(),
                CriadoEm: DateTime.Now // Ajustar conforme sua estrutura
            ))
            .ToListAsync();

        // 3. Calcular paginação
        var totalPaginas = (int)Math.Ceiling((decimal)totalRegistros / itensPorPagina);
        var temProxima = pagina < totalPaginas;
        var temAnterior = pagina > 1;

        return new PaginacaoDto<UsuarioPaginadoDto>(
            Itens: usuarios,
            PaginaAtual: pagina,
            TotalPaginas: totalPaginas,
            TotalRegistros: totalRegistros,
            TemProxima: temProxima,
            TemAnterior: temAnterior);
    }

    public async Task AtribuirRoleAsync(Guid clienteId, string novoRole)
    {
        // 1. Validar role
        if (!Enum.TryParse<UserRole>(novoRole, ignoreCase: true, out var roleEnum))
            throw new ArgumentException($"Role '{novoRole}' inválido.");

        // 2. Buscar cliente
        var cliente = await _context.Clientes.FindAsync(clienteId);
        if (cliente == null)
            throw new ArgumentException("Cliente não encontrado.");

        // 3. Atribuir role (usa método do domínio)
        cliente.AtribuirRole(roleEnum);

        // 4. Salvar
        _context.Clientes.Update(cliente);
        await _context.SaveChangesAsync();
    }
}
```

---

## 🔑 PASSO 10: Configurar DbContext

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Infrastructure/Data/ApplicationDbContext.cs`

**O que fazer:** Adicionar DbSet para RefreshToken e configuração.

```csharp
// Adicione ao DbContext:

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

// No método OnModelCreating, adicione:

    modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
```

---

## 🔑 PASSO 11: Criar Configuração para RefreshToken

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/RefreshTokenConfiguration.cs`

**O que é:** Configuração do Entity Framework para a entidade RefreshToken.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusEcommerce.Usuario.Infrastructure.Entities;

namespace NexusEcommerce.Usuario.Infrastructure.Data.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(rt => rt.Id);

        builder.Property(rt => rt.Token)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(rt => rt.IdentityUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(rt => rt.IpOrigem)
            .HasMaxLength(50);

        builder.Property(rt => rt.UserAgent)
            .HasMaxLength(500);

        // Índices
        builder.HasIndex(rt => new { rt.IdentityUserId, rt.Revogado });
        builder.HasIndex(rt => rt.ExpiraEm);
    }
}
```

---

## 🔑 PASSO 12: Modificar ClienteConfiguration para Incluir Role

### 📄 Arquivo: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs`

**O que fazer:** Adicionar mapeamento para a propriedade Role.

```csharp
// Dentro do método Configure, adicione:

    builder.Property(c => c.Role)
        .HasConversion<string>() // Armazena como string no banco
        .HasMaxLength(50);
```

---

## 🔑 PASSO 13: Criar Controller de Autenticação

### 📄 Arquivo: `src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs`

**O que é:** Endpoints de login, logout, refresh token e atribuição de roles.

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Exceptions;
using System.Security.Claims;

namespace NexusEcommerce.Usuario.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAutenticacaoService service) : ControllerBase
{
    /// <summary>
    /// Realiza login do usuário e retorna tokens
    /// </summary>
    /// <remarks>
    /// POST /api/auth/login
    /// 
    /// Exemplo de request:
    /// {
    ///     "email": "usuario@example.com",
    ///     "senha": "Senha123!"
    /// }
    /// 
    /// Retorna access token e refresh token válidos por 60 minutos e 7 dias respectivamente
    /// </remarks>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginInputModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var ipOrigem = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers.UserAgent.ToString();

            var resultado = await service.LoginAsync(
                model.Email,
                model.Senha,
                ipOrigem,
                userAgent);

            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
    }

    /// <summary>
    /// Renova o access token usando refresh token
    /// </summary>
    /// <remarks>
    /// POST /api/auth/refresh-token
    /// 
    /// Exemplo de request:
    /// {
    ///     "refreshToken": "eyJhbGciOiJIUzI1NiIs..."
    /// }
    /// 
    /// Retorna novo access token e novo refresh token
    /// </remarks>
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenInputModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            if (string.IsNullOrEmpty(identityId))
            {
                // Se veio no body
                var resultado = await service.RenovarTokenAsync(
                    model.RefreshToken,
                    model.IdentityId ?? string.Empty);
                return Ok(resultado);
            }

            var novoToken = await service.RenovarTokenAsync(
                model.RefreshToken,
                identityId);

            return Ok(novoToken);
        }
        catch (ArgumentException ex)
        {
            return Unauthorized(new { Erro = ex.Message });
        }
    }

    /// <summary>
    /// Realiza logout do usuário
    /// </summary>
    /// <remarks>
    /// POST /api/auth/logout
    /// 
    /// Requer autenticação JWT. Revoga o refresh token do usuário.
    /// </remarks>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutInputModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            await service.LogoutAsync(model.RefreshToken, identityId);

            return Ok(new { Mensagem = "Logout realizado com sucesso." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
    }

    /// <summary>
    /// Lista usuários cadastrados com paginação
    /// </summary>
    /// <remarks>
    /// GET /api/auth/usuarios?pagina=1&itensPorPagina=10
    /// 
    /// Requer autenticação JWT e role de Administrador ou Moderador
    /// </remarks>
    [Authorize(Roles = "Administrador,Moderador")]
    [HttpGet("usuarios")]
    public async Task<IActionResult> ListarUsuarios(
        [FromQuery] int pagina = 1,
        [FromQuery] int itensPorPagina = 10)
    {
        try
        {
            var resultado = await service.ListarUsuariosAsync(pagina, itensPorPagina);
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
    }

    /// <summary>
    /// Atribui um novo role (papel) a um usuário
    /// </summary>
    /// <remarks>
    /// PUT /api/auth/usuarios/{clienteId}/role
    /// 
    /// Exemplo de request:
    /// {
    ///     "novoRole": "Moderador"
    /// }
    /// 
    /// Roles disponíveis: Cliente, Moderador, Administrador
    /// Requer autenticação JWT e role de Administrador
    /// </remarks>
    [Authorize(Roles = "Administrador")]
    [HttpPut("usuarios/{clienteId:guid}/role")]
    public async Task<IActionResult> AtribuirRole(
        Guid clienteId,
        [FromBody] AtribuirRoleInputModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            await service.AtribuirRoleAsync(clienteId, model.NovoRole);
            return Ok(new { Mensagem = $"Role '{model.NovoRole}' atribuído com sucesso." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { Erro = ex.Message });
        }
    }
}
```

---

## 🔑 PASSO 14: Criar InputModels de Autenticação

### 📄 Arquivo: `src/NexusEcommerce.Usuario.API/Models/InputModels.cs`

**O que fazer:** Adicionar input models necessários para os novos endpoints.

```csharp
// Adicione ao final do arquivo:

/// <summary>
/// Input model para login
/// </summary>
public class LoginInputModel
{
    public string Email { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;
}

/// <summary>
/// Input model para refresh token
/// </summary>
public class RefreshTokenInputModel
{
    public string RefreshToken { get; set; } = string.Empty;
    public string? IdentityId { get; set; } // Opcional, se não vier no JWT
}

/// <summary>
/// Input model para logout
/// </summary>
public class LogoutInputModel
{
    public string RefreshToken { get; set; } = string.Empty;
}

/// <summary>
/// Input model para atribuir role
/// </summary>
public class AtribuirRoleInputModel
{
    public string NovoRole { get; set; } = string.Empty;
}
```

---

## 🔑 PASSO 15: Registrar Serviços no Program.cs

### 📄 Arquivo: `src/NexusEcommerce.Usuario.API/Program.cs`

**O que fazer:** Adicionar injeção de dependência para os novos serviços.

```csharp
// Após a seção de DI existente (linha 32-37), adicione:

// 2.5 SERVIÇOS DE AUTENTICAÇÃO
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();
```

---

## 🔑 PASSO 16: Atualizar appsettings.json

### 📄 Arquivo: `src/NexusEcommerce.Usuario.API/appsettings.json`

**O que fazer:** Adicionar configurações de expiração de tokens (se ainda não existir).

```json
{
  "Jwt": {
    "Secret": "sua-chave-secreta-super-super-segura-min-32-caracteres",
    "Issuer": "NexusEcommerce",
    "Audience": "NexusEcommerceUsers",
    "MinutosExpiracao": 60
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=NexusEcommerceDb;Trusted_Connection=true;TrustServerCertificate=true;"
  }
}
```

---

## 🔑 PASSO 17: Criar Migration

### 📝 Comando a executar no Terminal:

```powershell
cd "G:\bkp 13-04-2026\Projeto Nexus"
dotnet ef migrations add AddRefreshTokenAndRoles --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
dotnet ef database update --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

---

## 📊 Fluxos de Negócio

### 🔄 Fluxo 1: Login com Tokens

```
┌─────────────────┐
│ Cliente Envia   │
│ Email + Senha   │
└────────┬────────┘
         │
         ▼
┌──────────────────────────────┐
│ POST /api/auth/login         │
│ Valida no Identity           │
│ Gera Access Token (JWT)      │
│ Gera Refresh Token (aleatório)│
│ Salva Refresh Token no Banco │
└────────┬─────────────────────┘
         │
         ▼
┌─────────────────────┐
│ Retorna:            │
│ - accessToken       │
│ - refreshToken      │
│ - expiracao         │
│ - usuario           │
│ - role              │
└─────────────────────┘
```

### 🔄 Fluxo 2: Refresh Token

```
┌─────────────────────────┐
│ Access Token Expirou    │
│ Envia Refresh Token     │
└────────┬────────────────┘
         │
         ▼
┌──────────────────────────────────┐
│ POST /api/auth/refresh-token     │
│ Valida Refresh Token no Banco    │
│ Revoga Refresh Token Antigo      │
│ Gera Novo Access Token           │
│ Gera Novo Refresh Token          │
│ Salva Novo Refresh Token         │
└────────┬─────────────────────────┘
         │
         ▼
┌────────────────────────┐
│ Retorna:               │
│ - novoAccessToken      │
│ - novoRefreshToken     │
│ - expiracao            │
└────────────────────────┘
```

### 🔄 Fluxo 3: Logout

```
┌─────────────────────┐
│ Usuário quer Logout │
└────────┬────────────┘
         │
         ▼
┌──────────────────────────────────┐
│ POST /api/auth/logout            │
│ Requer: Authorization + Body     │
│ Revoga Refresh Token no Banco    │
│ (Invalida a sessão)              │
└────────┬─────────────────────────┘
         │
         ▼
┌────────────────────────┐
│ Retorna:               │
│ - Mensagem de Sucesso  │
└────────────────────────┘
```

### 🔄 Fluxo 4: Atribuição de Roles

```
┌──────────────────┐
│ Admin quer       │
│ Promover Usuário │
└────────┬─────────┘
         │
         ▼
┌────────────────────────────────────────┐
│ PUT /api/auth/usuarios/{id}/role       │
│ Requer: Authorization (Admin) + Body   │
│ Busca Cliente no Banco                 │
│ Chama método AtribuirRole() do domínio │
│ Salva alteração no Banco               │
└────────┬───────────────────────────────┘
         │
         ▼
┌────────────────────────┐
│ Retorna:               │
│ - Mensagem de Sucesso  │
└────────────────────────┘
```

---

## 🧪 Exemplos de Requisições HTTP

### 1️⃣ Login

```http
POST /api/auth/login HTTP/1.1
Host: localhost:5001
Content-Type: application/json

{
  "email": "usuario@example.com",
  "senha": "Senha123!"
}

RESPOSTA 200 OK:
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
  "expiracaoAccessToken": "2025-04-13T16:45:00Z",
  "usuario": "João Silva",
  "role": "Cliente"
}
```

### 2️⃣ Refresh Token

```http
POST /api/auth/refresh-token HTTP/1.1
Host: localhost:5001
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
}

RESPOSTA 200 OK:
{
  "novoAccessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "novoRefreshToken": "a9B8c7D6e5F4g3H2i1J0k9L8m7N6o5P...",
  "expiracaoAccessToken": "2025-04-13T17:45:00Z"
}
```

### 3️⃣ Logout

```http
POST /api/auth/logout HTTP/1.1
Host: localhost:5001
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
}

RESPOSTA 200 OK:
{
  "mensagem": "Logout realizado com sucesso."
}
```

### 4️⃣ Listar Usuários (com Paginação)

```http
GET /api/auth/usuarios?pagina=1&itensPorPagina=10 HTTP/1.1
Host: localhost:5001
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

RESPOSTA 200 OK:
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
    {
      "id": "550e8400-e29b-41d4-a716-446655440001",
      "nomeCompleto": "Maria Santos",
      "email": "maria@example.com",
      "cpf": "987.654.321-11",
      "role": "Moderador",
      "criadoEm": "2025-04-11T14:20:00Z"
    }
  ],
  "paginaAtual": 1,
  "totalPaginas": 5,
  "totalRegistros": 47,
  "temProxima": true,
  "temAnterior": false
}
```

### 5️⃣ Atribuir Role

```http
PUT /api/auth/usuarios/550e8400-e29b-41d4-a716-446655440000/role HTTP/1.1
Host: localhost:5001
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "novoRole": "Moderador"
}

RESPOSTA 200 OK:
{
  "mensagem": "Role 'Moderador' atribuído com sucesso."
}
```

---

## 🔒 Segurança - Checklist

- ✅ JWT validado em cada requisição `[Authorize]`
- ✅ Refresh tokens armazenados no banco (não em memória)
- ✅ Refresh tokens podem ser revogados (logout real)
- ✅ Nunca enviar senha em resposta
- ✅ Email/Senha validados com UserManager do Identity
- ✅ Roles definidas no JWT e aplicadas com `[Authorize(Roles = "...")]`
- ✅ IP e User Agent capturados para auditoria
- ✅ Tokens com TTL curto (60 min access, 7 dias refresh)
- ✅ Refresh tokens com vencimento no banco

---

## 📝 Dependências Necessárias

Certifique-se de que as seguintes NuGet packages estão instaladas:

```xml
<!-- No projeto API -->
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.0" />
<PackageReference Include="System.IdentityModel.Tokens.Jwt" Version="8.0.0" />

<!-- No projeto Infrastructure -->
<PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.0.0" />
<PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.0" />
```

---

## ✅ Ordem de Implementação Recomendada

1. **PASSO 1-3**: Criar estruturas de domínio (UserRole, RefreshToken, modificar Cliente)
2. **PASSO 4-6**: Criar DTOs e interfaces
3. **PASSO 7-9**: Implementar serviços (TokenService, AutenticacaoService)
4. **PASSO 10-11**: Configurar banco (DbContext, migrations)
5. **PASSO 12-14**: Criar controllers e input models
6. **PASSO 15-16**: Registrar DI e configurações
7. **PASSO 17**: Migrations e update do banco
8. **TESTES**: Testar cada endpoint com o Scalar/Postman

---

## 🧪 Testes Recomendados

### Testes Unitários:
- ✅ Validação de CPF
- ✅ Geração de access token
- ✅ Validação de refresh token
- ✅ Atribuição de roles

### Testes de Integração:
- ✅ Login com credenciais válidas
- ✅ Login com credenciais inválidas
- ✅ Refresh token com token válido
- ✅ Refresh token com token expirado
- ✅ Logout e invalidação
- ✅ Listagem com paginação
- ✅ Atribuição de roles (apenas admin)

---

## 📌 Resumo da Aula 02

| Funcionalidade | Status | Arquivo |
|---|---|---|
| Login com JWT | ✅ | AuthController.cs |
| Refresh Token | ✅ | AutenticacaoService.cs |
| Logout (revogação) | ✅ | TokenService.cs |
| Atribuição de Roles | ✅ | AtribuirRoleAsync |
| Listagem de Usuários | ✅ | ListarUsuariosAsync |
| Paginação | ✅ | PaginacaoDto |
| Segurança | ✅ | JWT + Roles |

---

## 🚀 Próximos Passos (Aula 03)

- [ ] Implementar testes unitários
- [ ] Implementar testes de integração
- [ ] Adicionar logging distribuído
- [ ] Rate limiting
- [ ] Recuperação de senha
- [ ] Autenticação OAuth2 (Google, Microsoft)

---

**Bom desenvolvimento! 🎉**
