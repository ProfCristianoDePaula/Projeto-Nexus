using NexusEcommerce.Usuario.Application.DTOs;

// Namespace que agrupa interfaces da camada de aplicação
namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// Interface que define as operações de autenticação de NEGÓCIO.
/// 
/// Diferença entre ITokenService e IAutenticacaoService:
/// 
/// ITokenService (PASSO 05):
/// - Operações de BAIXO NÍVEL com tokens
/// - Gera JWT, refresh token aleatório
/// - Valida e revoga refresh tokens
/// - NÃO sabe quem é o usuário
/// - Analogia: Máquina que fabrica chaves
/// 
/// IAutenticacaoService (este arquivo):
/// - Operações de NEGÓCIO usando tokens
/// - Autentica usuários (email + senha)
/// - Renova tokens de usuários específicos
/// - Faz logout de usuários específicos
/// - Lista usuários, atribui roles
/// - SABE quem é o usuário e valida credenciais
/// - Analogia: Gerente que decide qual chave dar para quem
/// 
/// FLUXO:
/// ──────
/// 1. AutenticacaoService.LoginAsync(email, senha)
///    ↓
/// 2. Valida email + senha com UserManager (ASP.NET Core Identity)
///    ↓
/// 3. Chama ITokenService.GerarAccessToken() → JWT
///    ↓
/// 4. Chama ITokenService.GerarRefreshToken() → Token aleatório
///    ↓
/// 5. Salva refresh token no banco (RefreshTokens table)
///    ↓
/// 6. Retorna LoginResponseDto com ambos os tokens
/// 
/// </summary>
public interface IAutenticacaoService
{
    Task<LoginResponseDto> LoginAsync(
        string email,
        string senha,
        string? ipOrigem = null,
        string? userAgent = null);

    Task<RefreshTokenResponseDto> RenovarTokenAsync(
        string refreshToken,
        string identityId);

    Task LogoutAsync(string refreshToken, string identityId);


    Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(
        int pagina = 1,
        int itensPorPagina = 10);


    Task<RegistrarResponseDto> RegistrarAsync(string email, string senha);
    /// <exception cref="DomainException">
    /// Lançado quando:
    /// - Cliente já possui o novo role (não há mudança)
    /// </exception>
    Task AtribuirRoleAsync(Guid clienteId, string novoRole);
}
