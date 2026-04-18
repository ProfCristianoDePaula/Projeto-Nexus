using Mapster;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Domain.Enums;
using NexusEcommerce.Usuario.Domain.Exceptions;
using NexusEcommerce.Usuario.Infrastructure.Data;
using NexusEcommerce.Usuario.Infrastructure.Entities;

namespace NexusEcommerce.Usuario.Infrastructure.Services;

/// <summary>
/// Implementação concreta de IAutenticacaoService.
/// 
/// Responsabilidades:
/// 1. Autenticar usuários (login com email + senha)
/// 2. Renovar tokens (usar refresh token para novo access token)
/// 3. Realizar logout (revogar refresh token)
/// 4. Listar usuários com paginação
/// 5. Atribuir roles a usuários
/// 
/// Orquestração:
/// - Coordena UserManager (Identity), ClienteService, TokenService, DbContext
/// - Aplica regras de negócio em camada de aplicação
/// - Delega operações técnicas a serviços especializados
/// 
/// Padrão: Dependency Injection
/// - Injetado como IAutenticacaoService (interface, não implementação)
/// - Consumido por AuthController
/// 
/// Segurança:
/// - Token Rotation: Ao renovar, revoga token antigo
/// - Logout Real: Marca refresh token como revogado no banco
/// - Validação de credenciais: ASP.NET Identity (bcrypt)
/// </summary>
public class AutenticacaoService(
    UserManager<IdentityUser> userManager,
    ApplicationDbContext context,
    IClienteService clienteService,
    ITokenService tokenService) : IAutenticacaoService
{
    /// <summary>
    /// Autentica um usuário com email e senha, gerando tokens JWT + Refresh.
    /// 
    /// FLUXO DE LOGIN DESACOPLADO (Independente de Cliente):
    /// ─────────────────────────────────────────────────────
    /// 1. Valida email + senha no ASP.NET Identity
    ///    - Email é identificador único no sistema
    ///    - Senha é armazenada com hash bcrypt (seguro)
    /// 
    /// 2. Tenta buscar Cliente associado ao email (OPCIONAL)
    ///    - Cliente é a entidade de negócio (dados adicionais do usuário)
    ///    - Pode existir Identity SEM Cliente (ainda está registrando)
    ///    - Se não existir Cliente, usa defaults do Identity
    /// 
    /// 3. Determina nome do usuário:
    ///    - Se Cliente existe: usa Cliente.NomeCompleto
    ///    - Se não existe: usa primeira parte do email (ex: "joao" de "joao@teste.com")
    /// 
    /// 4. Determina role do usuário:
    ///    - Se Cliente existe: usa Cliente.Role
    ///    - Se não existe: usa padrão UserRole.Cliente
    /// 
    /// 5. Gera Access Token (JWT)
    ///    - TTL: 60 minutos
    ///    - Claims: identityId, email, role
    ///    - Para requisições normais na API
    /// 
    /// 6. Gera Refresh Token (aleatório)
    ///    - TTL: 7 dias
    ///    - Armazenado no banco
    ///    - Para renovar access token sem pedir login de novo
    /// 
    /// 7. Salva Refresh Token no banco
    ///    - Permite rastrear sessões
    ///    - Permite logout (revogação)
    ///    - Permite auditoria (IP, User-Agent)
    /// 
    /// 8. Retorna LoginResponseDto
    ///    - AccessToken, RefreshToken, Usuario, Role, Expiração
    /// 
    /// SEGURANÇA:
    /// ──────────
    /// - Senha validada com bcrypt no Identity
    /// - Access Token é JWT assinado
    /// - Refresh Token é aleatório de 256 bits
    /// - Refresh Token é revogável (logout real)
    /// - Role sempre validado com Enum.TryParse (fallback para Cliente)
    /// 
    /// DESACOPLAMENTO:
    /// ───────────────
    /// Este fluxo não requer que Cliente exista no banco.
    /// Permite dois cenários de uso:
    /// A) Login de usuário com perfil completo (tem Cliente)
    /// B) Login de usuário recém-registrado (só tem Identity)
    /// </summary>
    /// <param name="email">
    /// Email do usuário para autenticar.
    /// 
    /// Tipo: string
    /// Origem: Usuário digita na interface
    /// 
    /// Validações:
    /// - Deve ser email válido (formato)
    /// - Deve existir no ASP.NET Identity
    /// - Deve estar associado a um Cliente
    /// 
    /// Exemplo: "joao@example.com"
    /// </param>
    /// <param name="senha">
    /// Senha do usuário em plaintext.
    /// 
    /// Tipo: string
    /// Origem: Usuário digita na interface
    /// 
    /// Observação: NUNCA armazenar em plaintext!
    /// - ASP.NET Identity faz hash com bcrypt
    /// - Senha é comparada com hash armazenado
    /// 
    /// Validações:
    /// - Deve ter 8+ caracteres
    /// - Deve ter letra maiúscula, minúscula, número
    /// 
    /// Exemplo: "SenhaSegura123"
    /// </param>
    /// <param name="ipOrigem">
    /// Endereço IP de origem da requisição (para auditoria).
    /// 
    /// Tipo: string (nullable)
    /// Origem: HttpContext.Connection.RemoteIpAddress
    /// 
    /// Usado para:
    /// - Auditoria: rastrear de onde veio o login
    /// - Segurança: detectar login de IP suspeito
    /// - Rastreabilidade: registrar no banco
    /// 
    /// Exemplo: "192.168.1.100" ou "::1" (localhost IPv6)
    /// </param>
    /// <param name="userAgent">
    /// User-Agent da requisição (para auditoria).
    /// 
    /// Tipo: string (nullable)
    /// Origem: request.Headers["User-Agent"]
    /// 
    /// Usado para:
    /// - Auditoria: rastrear qual app/navegador fez o login
    /// - Segurança: detectar user-agents suspeitos
    /// - Rastreabilidade: registrar no banco
    /// 
    /// Exemplo: "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
    /// </param>
    /// <returns>
    /// LoginResponseDto contendo:
    /// - AccessToken: JWT para usar em requisições normais
    /// - RefreshToken: Token para renovar access token
    /// - ExpiracaoAccessToken: DateTime de expiração do JWT
    /// - Usuario: Nome completo do usuário
    /// - Role: Papel do usuário (Cliente, Moderador, Administrador)
    /// 
    /// Exceções:
    /// - DomainException: Se email/senha incorretos
    /// - DomainException: Se Cliente não encontrado
    /// </returns>
    public async Task<LoginResponseDto> LoginAsync(
        string email, 
        string senha, 
        string? ipOrigem, 
        string? userAgent)
    {
        // Valida credenciais no ASP.NET Identity
        // UserManager.FindByEmailAsync: busca usuário por email normalizado
        // O Identity normaliza emails para lowercase automaticamente
        var identityUser = await userManager.FindByEmailAsync(email)
            ?? throw new DomainException("Email ou senha incorretos");

        // Valida senha comparando com hash bcrypt armazenado
        // CheckPasswordAsync: faz hash da senha informada e compara com hash no banco
        // Retorna false se senha incorreta (sem revelar qual erro exato)
        var passwordValid = await userManager.CheckPasswordAsync(identityUser, senha);
        if (!passwordValid)
            throw new DomainException("Email ou senha incorretos");

        // 🔄 ALTERAÇÃO: Tentar buscar Cliente, mas não é obrigatório
        // Se existe Cliente, usa dados dele (nome, role)
        // Se não existe, usa dados padrão do Identity
        var cliente = await clienteService.ObterPorEmailAsync(email);

        string nomeUsuario = cliente?.NomeCompleto ?? email.Split('@')[0];

        // Cliente.Role já é string, não precisa de ToString()
        // Usa padrão "Cliente" se Cliente não existe
        string roleUsuario = cliente?.Role ?? UserRole.Cliente.ToString();

        // Gera Access Token (JWT)
        // TokenService.GerarAccessToken: cria JWT com claims (sub, email, role)
        // TTL: 60 minutos (configurável em appsettings.json)
        // Assinado com HMACSHA256
        // Valida que roleUsuario é um role válido antes de fazer Enum.Parse
        if (!Enum.TryParse<UserRole>(roleUsuario, ignoreCase: true, out var role))
            role = UserRole.Cliente;  // Fallback para Cliente se role inválido

        var accessToken = tokenService.GerarAccessToken(
            identityUser.Id,      // sub (subject = identificador do usuário)
            identityUser.Email!,  // email claim
            role);                // role claim (padrão: Cliente)

        // Gera Refresh Token (aleatório e seguro)
        // TokenService.GerarRefreshToken: cria 32 bytes aleatórios (256 bits)
        // Convertidos para Base64
        var refreshToken = tokenService.GerarRefreshToken();

        // Cria entidade RefreshToken para armazenar no banco
        // RefreshToken entity:
        // - Id: GUID único
        // - Token: token aleatório (armazenado em plaintext, pode ser hasheado futuramente)
        // - IdentityUserId: FK para IdentityUser
        // - CriadoEm: DateTime.UtcNow (quando foi criado)
        // - ExpiraEm: 7 dias no futuro
        // - Revogado: false (ainda ativo)
        // - IpOrigem, UserAgent: auditoria
        var refreshTokenEntity = new RefreshToken
        {
            // Id = Guid.NewGuid() é feito no construtor padrão
            IdentityUserId = identityUser.Id,
            Token = refreshToken,
            CriadoEm = DateTime.UtcNow,

            // TTL: 7 dias (pode ser configurável)
            // Refresh token tem TTL longo para permite renovação por até 7 dias
            ExpiraEm = DateTime.UtcNow.AddDays(7),

            // Flags de controle
            Revogado = false,      // Ainda ativo (não foi feito logout)
            RevogadoEm = null,     // Não foi revogado ainda

            // Auditoria
            IpOrigem = ipOrigem,
            UserAgent = userAgent
        };

        // Persiste Refresh Token no banco
        // AddAsync: registra nova entidade no DbSet
        // SaveChangesAsync: executa INSERT no banco
        context.RefreshTokens.Add(refreshTokenEntity);
        await context.SaveChangesAsync();

        // Calcula tempo de expiração do access token
        // 60 minutos no futuro (mesmo que configurado no TokenService)
        var expiracaoAccessToken = DateTime.UtcNow.AddMinutes(60);

        // Retorna resposta de login bem-sucedido
        // LoginResponseDto: contém todos os tokens e informações do usuário
        return new LoginResponseDto(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiracaoAccessToken: expiracaoAccessToken,
            Usuario: nomeUsuario,
            Role: roleUsuario);  // "Cliente", "Moderador", "Administrador"
    }

    /// <summary>
    /// Renova o access token usando um refresh token válido.
    /// 
    /// PADRÃO DE TOKEN ROTATION:
    /// ────────────────────────
    /// Este método implementa "Token Rotation" - padrão de segurança que:
    /// 1. Valida o refresh token antigo
    /// 2. REVOGA o refresh token antigo (marca como revogado)
    /// 3. Emite novo access token + novo refresh token
    /// 4. Se alguém conseguir o token antigo: não funciona (foi revogado)
    /// 
    /// Benefícios:
    /// - Detecção de reuso: se token antigo for usado, detecta ataque
    /// - Proteção contra theft: token roubado fica inútil após usar uma vez
    /// - Limpeza: token antigo fica revogado no banco
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Cliente envia refresh token (salvo no localStorage, etc)
    /// 2. Servidor valida refresh token no banco
    /// 3. Se OK: revoga o antigo e emite novos tokens
    /// 4. Cliente armazena novos tokens
    /// 5. Próxima renovação usa novo refresh token
    /// 
    /// SEGURANÇA:
    /// ──────────
    /// - Validação: refresh token deve existir, não estar revogado, não expirado
    /// - Autenticidade: identityId vem do JWT (validado antes)
    /// - Rastreamento: todos os tokens revogados ficam registrados no banco
    /// </summary>
    /// <param name="refreshToken">
    /// O refresh token para renovar.
    /// 
    /// Tipo: string
    /// Formato: Base64 aleatório (256 bits)
    /// Origem: Recebido do cliente (localStorage, sessionStorage, etc)
    /// 
    /// Validações:
    /// - Deve existir no banco
    /// - Deve pertencer ao usuário (identityId)
    /// - Deve não estar revogado
    /// - Deve não estar expirado
    /// 
    /// Exemplo: "PH1CrxuMWdIvT8m9lK2pqR3sTuVwXyZaBcDeFgHiJkL="
    /// </param>
    /// <param name="identityId">
    /// ID do usuário que está renovando.
    /// 
    /// Tipo: string
    /// Origem: JWT claim "sub" (NameIdentifier)
    /// Validado por: Middleware de autenticação antes de chamar este método
    /// 
    /// Função: Garantir que refresh token pertence ao usuário
    /// Segurança: Evita que Usuario A use refresh token de Usuario B
    /// 
    /// Exemplo: "550e8400-e29b-41d4-a716-446655440000"
    /// </param>
    /// <returns>
    /// RefreshTokenResponseDto contendo:
    /// - NovoAccessToken: Novo JWT (60 min)
    /// - NovoRefreshToken: Novo token aleatório (7 dias)
    /// - ExpiracaoAccessToken: DateTime de expiração do novo JWT
    /// 
    /// Exceções:
    /// - DomainException: Se refresh token inválido/expirado/revogado
    /// - DomainException: Se Cliente não encontrado
    /// </returns>
    public async Task<RefreshTokenResponseDto> RenovarTokenAsync(
        string refreshToken, 
        string identityId)
    {
        // Valida refresh token no banco
        // TokenService.ValidarRefreshTokenAsync: verifica:
        // - Token existe?
        // - Não foi revogado?
        // - Não expirou?
        // Retorna true se OK, false se inválido
        var isValidRefreshToken = await tokenService.ValidarRefreshTokenAsync(
            refreshToken, 
            identityId);
        
        // Se refresh token é inválido, nega a renovação
        // Cliente precisa fazer login de novo
        if (!isValidRefreshToken)
            throw new DomainException("Refresh token inválido, expirado ou revogado. Faça login novamente.");

        // Busca Cliente por IdentityId
        // ClienteService.ObterPorIdentityIdAsync: consulta Clientes por identityId
        // Retorna dados do cliente (email, role, nome)
        var cliente = await clienteService.ObterPorIdentityIdAsync(identityId)
            ?? throw new DomainException("Cliente não encontrado");

        // REVOGA refresh token antigo (Token Rotation - segurança)
        // TokenService.RevogarRefreshTokenAsync: marca como revogado no banco
        // Resultado: token antigo nunca mais funciona
        // Efeito: se token foi roubado, fica inútil após usar uma vez
        await tokenService.RevogarRefreshTokenAsync(refreshToken, identityId);

        // Gera novo Access Token (JWT com 60 min TTL)
        // TokenService.GerarAccessToken: cria novo JWT
        // Claims: sub (identityId), email, role, exp, iat, etc
        var novoAccessToken = tokenService.GerarAccessToken(
            identityId,
            cliente.Email,
            (UserRole)Enum.Parse(typeof(UserRole), cliente.Role));

        // Gera novo Refresh Token (256 bits aleatórios)
        // TokenService.GerarRefreshToken: cria novo token aleatório
        // Base64 encoded
        var novoRefreshToken = tokenService.GerarRefreshToken();

        // Cria nova entidade RefreshToken para armazenar no banco
        var novoRefreshTokenEntity = new RefreshToken
        {
            IdentityUserId = identityId,
            Token = novoRefreshToken,
            CriadoEm = DateTime.UtcNow,
            ExpiraEm = DateTime.UtcNow.AddDays(7),
            Revogado = false,
            RevogadoEm = null,
            IpOrigem = null,      // Poderia capturar IP de HttpContext
            UserAgent = null      // Poderia capturar User-Agent
        };

        // Persiste novo Refresh Token no banco
        context.RefreshTokens.Add(novoRefreshTokenEntity);
        await context.SaveChangesAsync();

        // Calcula expiração do novo access token
        var expiracaoAccessToken = DateTime.UtcNow.AddMinutes(60);

        // Retorna novos tokens
        return new RefreshTokenResponseDto(
            NovoAccessToken: novoAccessToken,
            NovoRefreshToken: novoRefreshToken,
            ExpiracaoAccessToken: expiracaoAccessToken);
    }

    /// <summary>
    /// Realiza logout revogando o refresh token.
    /// 
    /// LOGOUT REAL:
    /// ────────────
    /// Este método implementa logout de verdade (não apenas client-side):
    /// 1. Marca refresh token como revogado no banco
    /// 2. Token nunca mais pode ser usado
    /// 3. Logout é imediato no servidor
    /// 4. Mesmo que alguém conseguir o token: não funciona
    /// 
    /// Diferença:
    /// Sem revogação: Usuário deleta localStorage, mas servidor não sabe
    ///                Se alguém roubou o token, pode usar por 7 dias
    /// 
    /// Com revogação: Usuário deleta localStorage E servidor revoga
    ///                Se alguém roubou o token, não funciona no banco
    /// 
    /// FLUXO DE LOGOUT:
    /// ────────────────
    /// 1. Usuário clica em "Logout"
    /// 2. Cliente envia: DELETE /api/auth/logout + { refreshToken }
    /// 3. Servidor chama: LogoutAsync(refreshToken, identityId)
    /// 4. Servidor revoga refresh token no banco
    /// 5. Servidor responde: 200 OK
    /// 6. Cliente apaga tokens locais (localStorage)
    /// 7. Usuário é redirecionado para login
    /// 
    /// SEGURANÇA:
    /// ──────────
    /// - Logout imediato: não precisa esperar TTL expirar
    /// - Sem risco: mesmo se alguém conseguir o token, não funciona
    /// - Auditoria: registra quando foi feito logout
    /// </summary>
    /// <param name="refreshToken">
    /// O refresh token a revogar (logout).
    /// 
    /// Tipo: string
    /// Origem: Cliente envia na requisição de logout
    /// 
    /// Exemplo: "PH1CrxuMWdIvT8m9lK2pqR3sTuVwXyZaBcDeFgHiJkL="
    /// </param>
    /// <param name="identityId">
    /// ID do usuário que está fazendo logout.
    /// 
    /// Tipo: string
    /// Origem: JWT claim "sub"
    /// 
    /// Função: Garantir que está revogando próprio token
    /// </param>
    public async Task LogoutAsync(string refreshToken, string identityId)
    {
        // Revoga refresh token
        // TokenService.RevogarRefreshTokenAsync: marca como revogado no banco
        // Resultado:
        // - Revogado = true
        // - RevogadoEm = DateTime.UtcNow
        // - Token fica inutilizável
        await tokenService.RevogarRefreshTokenAsync(refreshToken, identityId);

        // Logout concluído
        // Não precisa fazer mais nada
        // Cliente apagará tokens locais
        // Próxima requisição sem Authorization header será rejeitada (401)
    }

    /// <summary>
    /// Lista todos os usuários (clientes) com paginação.
    /// 
    /// PAGINAÇÃO:
    /// ──────────
    /// Em vez de retornar TODOS os usuários (ineficiente para muitos registros),
    /// retorna uma página por vez:
    /// 
    /// Exemplo: 100 usuários, 10 por página = 10 páginas
    /// - Página 1: usuários 1-10
    /// - Página 2: usuários 11-20
    /// - Página 3: usuários 21-30
    /// etc...
    /// 
    /// Benefícios:
    /// - Performance: consulta menor (menos registros)
    /// - UX: carrega rápido (menos dados na rede)
    /// - Escalabilidade: funciona com muitos registros
    /// 
    /// IMPLEMENTAÇÃO:
    /// ──────────────
    /// 1. Conta total de registros (sem paginação)
    /// 2. Calcula total de páginas
    /// 3. Busca registros da página específica (Skip + Take)
    /// 4. Mapeia para DTOs
    /// 5. Retorna PaginacaoDto com metadados
    /// </summary>
    /// <param name="pagina">
    /// Número da página a retornar (1-based).
    /// 
    /// Tipo: int
    /// Validação: deve ser >= 1
    /// 
    /// Exemplo:
    /// - pagina = 1: primeira página
    /// - pagina = 2: segunda página
    /// - pagina = 3: terceira página
    /// </param>
    /// <param name="itensPorPagina">
    /// Quantos usuários por página.
    /// 
    /// Tipo: int
    /// Validação: deve ser > 0
    /// 
    /// Exemplo:
    /// - itensPorPagina = 10: mostra 10 usuários por página
    /// - itensPorPagina = 25: mostra 25 usuários por página
    /// - itensPorPagina = 50: mostra 50 usuários por página
    /// </param>
    /// <returns>
    /// PaginacaoDto<UsuarioPaginadoDto> contendo:
    /// - Itens: lista de usuários na página
    /// - PaginaAtual: página sendo visualizada
    /// - TotalPaginas: quantas páginas existem no total
    /// - TotalRegistros: quantidade total de usuários
    /// - TemProxima: bool indicando se existe próxima página
    /// - TemAnterior: bool indicando se existe página anterior
    /// 
    /// Exceções:
    /// - ArgumentException: Se pagina < 1 ou itensPorPagina <= 0
    /// </returns>
    public async Task<PaginacaoDto<UsuarioPaginadoDto>> ListarUsuariosAsync(
        int pagina, 
        int itensPorPagina)
    {
        // Valida parâmetros de paginação
        if (pagina < 1)
            throw new ArgumentException("Página deve ser >= 1", nameof(pagina));
        if (itensPorPagina <= 0)
            throw new ArgumentException("Itens por página deve ser > 0", nameof(itensPorPagina));

        // Conta total de clientes no banco
        // CountAsync: executa COUNT(*) no SQL
        // Sem filtro: conta TODOS os clientes
        var totalRegistros = await context.Clientes.CountAsync();

        // Calcula total de páginas
        // Fórmula: (totalRegistros + itensPorPagina - 1) / itensPorPagina
        // Exemplo: 25 registros, 10 por página
        // (25 + 10 - 1) / 10 = 34 / 10 = 3 páginas (arredonda para cima)
        var totalPaginas = (totalRegistros + itensPorPagina - 1) / itensPorPagina;

        // Calcula quantos registros pular (Skip)
        // Fórmula: (pagina - 1) * itensPorPagina
        // Exemplo: página 2, 10 por página
        // (2 - 1) * 10 = 10 (pula 10 registros, começa no 11º)
        var skip = (pagina - 1) * itensPorPagina;

        // Busca clientes da página especificada
        // Skip(skip): pula X registros
        // Take(itensPorPagina): pega Y registros
        // ToListAsync: executa query no banco (assincronamente)
        var clientes = await context.Clientes
            .Skip(skip)
            .Take(itensPorPagina)
            .ToListAsync();

        // Mapeia Cliente → UsuarioPaginadoDto
        // Mapster: transforma entidade de domínio em DTO de aplicação
        // DTO contém apenas dados públicos (sem dados internos)
        var usuariosDtos = clientes
            .Select(c => c.Adapt<UsuarioPaginadoDto>())
            .ToList();

        // Calcula flags de navegação
        // TemProxima: existe página após esta?
        var temProxima = pagina < totalPaginas;
        
        // TemAnterior: existe página antes desta?
        var temAnterior = pagina > 1;

        // Retorna resultado paginado
        return new PaginacaoDto<UsuarioPaginadoDto>(
            Itens: usuariosDtos,
            PaginaAtual: pagina,
            TotalPaginas: totalPaginas,
            TotalRegistros: totalRegistros,
            TemProxima: temProxima,
            TemAnterior: temAnterior);
    }

    /// <summary>
    /// Atribui um novo role (papel) a um usuário.
    /// 
    /// ROLES NO SISTEMA:
    /// ─────────────────
    /// Cliente (padrão): Usuário normal, pode fazer compras
    /// Moderador: Pode moderar conteúdo, tem acesso adicional
    /// Administrador: Acesso total ao sistema
    /// 
    /// CONTROLE DE ACESSO:
    /// ───────────────────
    /// Este método deve ser protegido com autorização:
    /// [Authorize(Roles = "Administrador")]
    /// public async Task<IActionResult> AtribuirRole(AtribuirRoleRequest request)
    /// 
    /// Apenas Administrador pode chamar este endpoint
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Valida que novoRole é um role válido (enum)
    /// 2. Busca Cliente por ID
    /// 3. Chama método de domínio Cliente.AtribuirRole(novoRole)
    ///    - Valida no domínio (não deixa atribuir role igual ao atual)
    /// 4. Salva mudança no banco
    /// 5. Concluído
    /// 
    /// SEGURANÇA:
    /// ──────────
    /// - Apenas admin pode chamar (autorização no controller)
    /// - Validação no domínio (não deixa role igual)
    /// - Auditoria: mudança registrada no banco (UpdatedAt)
    /// </summary>
    /// <param name="clienteId">
    /// ID do cliente para atribuir novo role.
    /// 
    /// Tipo: Guid
    /// Origem: Requisição do admin
    /// 
    /// Validação: deve existir no banco
    /// 
    /// Exemplo: "550e8400-e29b-41d4-a716-446655440000"
    /// </param>
    /// <param name="novoRole">
    /// Novo role (papel) para atribuir.
    /// 
    /// Tipo: string
    /// Valores válidos: "Cliente", "Moderador", "Administrador"
    /// 
    /// Validação: deve ser um dos valores acima (case-sensitive)
    /// 
    /// Exemplo: "Moderador"
    /// </param>
    /// <returns>
    /// Task (void): método não retorna dados, apenas executa ação
    /// 
    /// Exceções:
    /// - ArgumentException: Se role inválido
    /// - DomainException: Se cliente não encontrado
    /// - DomainException: Se role igual ao atual (domínio)
    /// </returns>
    public async Task AtribuirRoleAsync(Guid clienteId, string novoRole)
    {
        // Valida que novoRole é um valor válido do enum UserRole
        // Enum.TryParse: tenta converter string para enum
        // Terceiro parâmetro true: ignora case (maiúsculas/minúsculas)
        // out var role: retorna o enum se conversão bem-sucedida
        var isValidRole = Enum.TryParse<UserRole>(
            novoRole, 
            ignoreCase: true, 
            out var role);
        
        // Se role é inválido, nega a operação
        if (!isValidRole)
            throw new ArgumentException(
                $"Role '{novoRole}' é inválido. Valores válidos: Cliente, Moderador, Administrador",
                nameof(novoRole));

        // Busca Cliente por ID
        // FirstOrDefaultAsync: retorna primeiro ou null
        // WHERE Cliente.Id == clienteId
        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Id == clienteId)
            ?? throw new DomainException("Cliente não encontrado");

        // Atribui novo role (método de domínio)
        // Cliente.AtribuirRole: valida no domínio se role é diferente do atual
        // Lança DomainException se role é igual ao atual
        cliente.AtribuirRole(role);

        // Marca entidade como modificada
        // EF Core normalmente rastreia mudanças automaticamente
        // Explícito: deixa clara a intenção
        context.Clientes.Update(cliente);

        // Persiste mudança no banco
        // SaveChangesAsync: executa UPDATE Cliente SET Role = @role WHERE Id = @id
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Implementação do registro de novo usuário.
    /// 
    /// RESPONSABILIDADE: Criar apenas a identidade de autenticação (IdentityUser)
    /// 
    /// ⚠️ IMPORTANTE: Este método NÃO cria Cliente!
    /// A criação de Cliente é responsabilidade de outro serviço/endpoint (CompletarPerfil)
    /// 
    /// RAZÃO: Desacoplamento entre Autenticação e Entidades de Negócio
    /// - Identidade é sobre autenticação (Email + Senha)
    /// - Cliente é uma entidade de negócio específica
    /// - No futuro, pode haver outros tipos de usuários (Admin, Gerenciador, etc)
    /// - Cada tipo de usuário pode ter suas próprias entidades associadas
    /// 
    /// ETAPAS:
    /// ───────
    /// 1. Validação de entrada (email, senha não vazios)
    /// 2. Verificação de unicidade (email já existe?)
    /// 3. Criação no ASP.NET Core Identity (usuário + hash de senha)
    /// 4. Retorno de sucesso
    /// 
    /// PRÓXIMAS ETAPAS (Endpoint separado: Completar Perfil):
    /// ───────────────
    /// 1. Criar entidade Cliente com dados completos
    /// 2. Atribuir role apropriado
    /// 3. Adicionar endereço e informações adicionais
    /// </summary>
    public async Task<RegistrarResponseDto> RegistrarAsync(string email, string senha)
    {
        // 🔴 ETAPA 1: Validação de Entrada
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email é obrigatório.");

        if (string.IsNullOrWhiteSpace(senha))
            throw new ArgumentException("Senha é obrigatória.");


        // 🟠 ETAPA 2: Verificação de Unicidade
        var usuarioExistente = await userManager.FindByEmailAsync(email);
        if (usuarioExistente is not null)
            throw new ArgumentException("Email já cadastrado.");


        // 🟡 ETAPA 3: Criação no ASP.NET Core Identity
        // ⚠️ APENAS Identidade, sem Cliente
        var novoUsuario = new IdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false
        };

        var resultadoIdentity = await userManager.CreateAsync(novoUsuario, senha);

        if (!resultadoIdentity.Succeeded)
        {
            var mensagensErro = string.Join(", ", 
                resultadoIdentity.Errors.Select(e => e.Description));
            throw new ArgumentException($"Erro ao criar usuário: {mensagensErro}");
        }


        // 🟢 ETAPA 4: Retorno de Sucesso
        // Usuario foi criado apenas com autenticação
        // Próxima etapa: completar perfil (criar Cliente)
        return new RegistrarResponseDto(
            Mensagem: "Conta criada com sucesso! Agora complete seu perfil para começar."
        );
    }
}
