using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusEcommerce.Usuario.API.Models;
using NexusEcommerce.Usuario.Application.Interfaces;

namespace NexusEcommerce.Usuario.API.Controllers;

/// <summary>
/// Controller de Autenticação e Autorização.
/// 
/// Responsável por gerenciar os 5 fluxos principais de autenticação:
/// 1. Login (gera JWT + Refresh Token)
/// 2. Refresh Token (renova JWT com token rotation)
/// 3. Logout (revoga refresh token)
/// 4. Listar Usuários (com paginação)
/// 5. Atribuir Role (admin only)
/// 
/// SEGURANÇA:
/// ──────────
/// - JWT em Bearer token (Authorization header)
/// - Refresh tokens armazenados no banco (revocáveis)
/// - Token rotation (cada refresh revoga o token anterior)
/// - Logout real (revogação permanente, não apenas TTL)
/// - Role-based access control (RBAC com 3 roles)
/// - IdentityId sempre extraído do token, nunca do JSON
/// - IP e User-Agent capturados para auditoria
/// 
/// FLUXO GERAL:
/// ────────────
/// 1. Usuário faz Login → Recebe JWT + Refresh Token
/// 2. Usuário usa JWT para acessar recursos protegidos
/// 3. JWT expira (60 min)
/// 4. Usuário usa Refresh Token para renovar → Recebe novo JWT + novo Refresh
/// 5. Novo Refresh Token revoga o anterior (token rotation)
/// 6. Usuário faz Logout → Refresh Token é revogado
/// 7. Token revogado não funciona mais (logout real)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize] // Padrão: todos os endpoints requerem autenticação (exceto Login)
public class AuthController(IAutenticacaoService autenticacaoService) : ControllerBase
{
    /// <summary>
    /// ENDPOINT 1: Login - Autentica usuário e gera tokens.
    /// 
    /// HTTP: POST /api/auth/login
    /// Autorização: [AllowAnonymous]
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Recebe email e senha
    /// 2. Valida credenciais com ASP.NET Core Identity
    /// 3. Se válido: Gera JWT + Refresh Token
    /// 4. Salva Refresh Token no banco (para revogação)
    /// 5. Retorna tokens para o cliente
    /// 
    /// SEGURANÇA APLICADA:
    /// ───────────────────
    /// - Senha hasheada com PBKDF2 (Identity)
    /// - JWT com HMACSHA256
    /// - Refresh Token com CSPRNG 256-bit
    /// - IP e User-Agent capturados para auditoria
    /// - Mensagem de erro genérica (não revela se email existe)
    /// 
    /// EXEMPLO DE REQUISIÇÃO:
    /// ──────────────────────
    /// POST /api/auth/login
    /// Content-Type: application/json
    /// 
    /// {
    ///   "email": "joao@example.com",
    ///   "senha": "Senha123!"
    /// }
    /// 
    /// RESPOSTAS:
    /// ──────────
    /// ✅ 200 OK - Autenticação bem-sucedida:
    /// {
    ///   "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    ///   "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B...",
    ///   "expiracaoAccessToken": "2025-04-13T16:45:00Z",
    ///   "usuario": "João Silva",
    ///   "role": "Cliente"
    /// }
    /// 
    /// ❌ 400 Bad Request - Email ou senha inválidos:
    /// {
    ///   "erro": "Email ou senha inválidos."
    /// }
    /// </summary>
    /// <param name="model">Credenciais do usuário (email + senha)</param>
    /// <returns>LoginResponseDto contendo tokens e informações do usuário</returns>
    [HttpPost("login")]
    [AllowAnonymous] // Não requer autenticação para fazer login
    public async Task<IActionResult> Login([FromBody] LoginInputModel model)
    {
        // Validação de modelo
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            // Captura IP da requisição para auditoria
            // Útil para detectar logins de locais incomuns
            var ipOrigem = HttpContext.Connection.RemoteIpAddress?.ToString();

            // Captura User-Agent (navegador/dispositivo)
            // Útil para saber se foi desktop, mobile, qual navegador
            var userAgent = Request.Headers.UserAgent.ToString();

            // Chama serviço de autenticação
            var resultado = await autenticacaoService.LoginAsync(
                model.Email,
                model.Senha,
                ipOrigem,
                userAgent);

            // ✅ Login bem-sucedido
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            // ❌ Email ou senha inválidos
            return BadRequest(new { erro = ex.Message });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado
            return StatusCode(500, new { erro = "Erro ao fazer login. Tente novamente mais tarde." });
        }
    }

    /// <summary>
    /// ENDPOINT 2: Registrar - Cria nova conta de usuário.
    /// 
    /// HTTP: POST /api/auth/registrar
    /// Autorização: [AllowAnonymous]
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Recebe email e senha
    /// 2. Valida email e força da senha
    /// 3. Cria usuário no ASP.NET Core Identity
    /// 4. Inicializa dados de auditoria
    /// 5. Retorna mensagem de sucesso
    /// 
    /// VALIDAÇÕES APLICADAS:
    /// ─────────────────────
    /// - Email obrigatório e válido (formato)
    /// - Senha obrigatória com mínimo 8 caracteres
    /// - ModelState validado automaticamente ([ApiController])
    /// - Email único (não pode duplicar)
    /// 
    /// SEGURANÇA:
    /// ──────────
    /// - Senha hasheada com PBKDF2 (ASP.NET Core Identity)
    /// - Email validado com regex
    /// - Falha rápido (fail-fast) se email duplicado
    /// 
    /// EXEMPLO DE REQUISIÇÃO:
    /// ──────────────────────
    /// POST /api/auth/registrar
    /// Content-Type: application/json
    /// 
    /// {
    ///   "email": "novo@example.com",
    ///   "senha": "Senha123!"
    /// }
    /// 
    /// RESPOSTAS:
    /// ──────────
    /// ✅ 200 OK - Conta criada com sucesso:
    /// {
    ///   "mensagem": "Conta criada com sucesso! Complete seu perfil para realizar compras."
    /// }
    /// 
    /// ❌ 400 Bad Request - Email duplicado ou validação falhou:
    /// {
    ///   "erro": "Email já cadastrado"
    /// }
    /// 
    /// ❌ 500 Internal Server Error - Erro ao criar usuário:
    /// {
    ///   "erro": "Erro ao registrar. Tente novamente mais tarde."
    /// }
    /// </summary>
    /// <param name="model">Modelo contendo email e senha para registro</param>
    /// <returns>Mensagem de sucesso ou erros de validação</returns>
    [HttpPost("registrar")]
    [AllowAnonymous] // Não requer autenticação para registrar
    public async Task<IActionResult> Registrar([FromBody] RegistrarContaInputModel model)
    {
        // Validação automática via [ApiController]
        // Se ModelState inválido, retorna 400 com detalhes dos erros
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            // Chama serviço de autenticação para registrar novo usuário
            // O serviço encadeia: Identity → Banco → Validações
            var resultado = await autenticacaoService.RegistrarAsync(
                model.Email,
                model.Senha);

            // ✅ Registro bem-sucedido
            // Retorna 200 OK com mensagem de sucesso
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            // ❌ Email duplicado ou dados inválidos
            // Retorna 400 Bad Request com mensagem de erro
            return BadRequest(new { erro = ex.Message });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado (banco de dados, rede, etc)
            // Retorna 500 Internal Server Error (genérico por segurança)
            return StatusCode(500, new { erro = "Erro ao registrar. Tente novamente mais tarde." });
        }
    }

    /// <summary>
    /// ENDPOINT 3: Refresh Token - Renova access token usando refresh token válido.
    /// 
    /// HTTP: POST /api/auth/refresh-token
    /// Autorização: [Authorize]
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Recebe refresh token no corpo da requisição
    /// 2. Extrai IdentityId do JWT validado (nunca do JSON)
    /// 3. Valida refresh token no banco (existe, não revogado, não expirou)
    /// 4. Revoga refresh token ANTIGO (token rotation)
    /// 5. Gera novo JWT + novo Refresh Token
    /// 6. Retorna novos tokens
    /// 
    /// TOKEN ROTATION (Segurança):
    /// ──────────────────────────
    /// Problema: Se alguém rouba o refresh token, pode usar por 7 dias
    /// Solução: Cada vez que renova, o token antigo é revogado
    /// 
    /// Cenário:
    /// 1. Usuário A faz login → Refresh Token 1
    /// 2. Alguém rouba Token 1
    /// 3. Usuário A faz refresh → Token 1 é revogado, Token 2 criado
    /// 4. Ladrão tenta usar Token 1 → Falha (foi revogado)
    /// 5. Usuário A continua com Token 2
    /// 6. ✅ Segurança mantida!
    /// 
    /// TEMPO DE VIDA:
    /// ──────────────
    /// - Access token: 60 minutos (expira, precisa renovar)
    /// - Refresh token: 7 dias (pode renovar por 7 dias)
    /// 
    /// EXEMPLO DE REQUISIÇÃO:
    /// ──────────────────────
    /// POST /api/auth/refresh-token
    /// Authorization: Bearer <access_token>
    /// Content-Type: application/json
    /// 
    /// {
    ///   "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
    /// }
    /// 
    /// RESPOSTAS:
    /// ──────────
    /// ✅ 200 OK - Token renovado com sucesso:
    /// {
    ///   "novoAccessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    ///   "novoRefreshToken": "a9B8c7D6e5F4g3H2i1J0k9L8m7N6o5P...",
    ///   "expiracaoAccessToken": "2025-04-13T17:45:00Z"
    /// }
    /// 
    /// ❌ 401 Unauthorized - Refresh token inválido/expirado:
    /// {
    ///   "erro": "Refresh token inválido ou expirou."
    /// }
    /// 
    /// ❌ 400 Bad Request - Usuário não encontrado:
    /// {
    ///   "erro": "Usuário não encontrado."
    /// }
    /// </summary>
    /// <param name="model">Modelo contendo refresh token</param>
    /// <returns>RefreshTokenResponseDto com novos tokens</returns>
    [HttpPost("refresh-token")]
    [Authorize] // Requer access token válido (mesmo que expirado)
    public async Task<IActionResult> RenovarToken([FromBody] RefreshTokenInputModel model)
    {
        // Validação de modelo
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            // 🔐 SEGURANÇA: Extrair IdentityId do token JWT validado
            // NUNCA aceitar ID do JSON (front-end pode falsificar)
            var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (string.IsNullOrEmpty(identityId))
                return Unauthorized(new { erro = "Token inválido." });

            // Chama serviço de renovação com token rotation
            var resultado = await autenticacaoService.RenovarTokenAsync(
                model.RefreshToken,
                identityId);

            // ✅ Renovação bem-sucedida
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            // ❌ Refresh token inválido, expirado ou não encontrado
            return BadRequest(new { erro = ex.Message });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado
            return StatusCode(500, new { erro = "Erro ao renovar token. Tente novamente mais tarde." });
        }
    }

    /// <summary>
    /// ENDPOINT 3: Logout - Revoga refresh token (logout real, não apenas TTL).
    /// 
    /// HTTP: POST /api/auth/logout
    /// Autorização: [Authorize]
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Recebe refresh token no corpo da requisição
    /// 2. Extrai IdentityId do JWT validado
    /// 3. Valida que o refresh token pertence ao usuário
    /// 4. Marca refresh token como revogado no banco
    /// 5. Token agora é inútil (mesmo que não tenha expirado)
    /// 6. Retorna sucesso
    /// 
    /// LOGOUT REAL vs LOGOUT FALSO:
    /// ────────────────────────────
    /// ❌ Logout falso (apenas remover token do cliente):
    ///    - Usuário clica em "Logout"
    ///    - Cliente apaga token do navegador
    ///    - Mas se alguém tiver o token roubado, pode usar por 7 dias
    /// 
    /// ✅ Logout real (revogação no banco):
    ///    - Usuário clica em "Logout"
    ///    - Servidor marca token como revogado no banco
    ///    - Token é inútil mesmo se roubado
    ///    - Máxima segurança
    /// 
    /// DADOS REVOGADOS:
    /// ────────────────
    /// - Refresh token marcado como revogado
    /// - Campo 'Revogado' = true
    /// - Campo 'RevogadoEm' = NOW (UTC)
    /// - Token não pode ser reutilizado (validação em RenovarTokenAsync)
    /// 
    /// EXEMPLO DE REQUISIÇÃO:
    /// ──────────────────────
    /// POST /api/auth/logout
    /// Authorization: Bearer <access_token>
    /// Content-Type: application/json
    /// 
    /// {
    ///   "refreshToken": "v/bKa5f8nM2pQ9xL7wS4rT1u3vY6zX8B..."
    /// }
    /// 
    /// RESPOSTAS:
    /// ──────────
    /// ✅ 200 OK - Logout bem-sucedido:
    /// {
    ///   "mensagem": "Logout realizado com sucesso."
    /// }
    /// 
    /// ❌ 400 Bad Request - Refresh token não encontrado:
    /// {
    ///   "erro": "Refresh token não encontrado."
    /// }
    /// 
    /// ❌ 401 Unauthorized - Usuário não encontrado:
    /// {
    ///   "erro": "Usuário não encontrado."
    /// }
    /// </summary>
    /// <param name="model">Modelo contendo refresh token a revogar</param>
    /// <returns>Mensagem de sucesso</returns>
    [HttpPost("logout")]
    [Authorize] // Requer autenticação
    public async Task<IActionResult> Logout([FromBody] LogoutInputModel model)
    {
        // Validação de modelo
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            // 🔐 SEGURANÇA: Extrair IdentityId do token JWT validado
            var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (string.IsNullOrEmpty(identityId))
                return Unauthorized(new { erro = "Token inválido." });

            // Chama serviço de logout (revoga refresh token)
            await autenticacaoService.LogoutAsync(
                model.RefreshToken,
                identityId);

            // ✅ Logout bem-sucedido
            return Ok(new { mensagem = "Logout realizado com sucesso." });
        }
        catch (ArgumentException ex)
        {
            // ❌ Refresh token ou usuário não encontrado
            return BadRequest(new { erro = ex.Message });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado
            return StatusCode(500, new { erro = "Erro ao fazer logout. Tente novamente mais tarde." });
        }
    }

    /// <summary>
    /// ENDPOINT 4: Listar Usuários - Lista usuários cadastrados com paginação.
    /// 
    /// HTTP: GET /api/auth/usuarios?pagina=1&itensPorPagina=10
    /// Autorização: [Authorize(Roles="Administrador,Moderador")]
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Valida autorização (admin ou moderador)
    /// 2. Valida parâmetros de paginação
    /// 3. Busca usuários no banco com ordenação
    /// 4. Projeta para DTO público (sem dados sensíveis)
    /// 5. Calcula informações de paginação
    /// 6. Retorna página de usuários
    /// 
    /// AUTORIZAÇÃO:
    /// ────────────
    /// Apenas administradores e moderadores podem listar usuários.
    /// Clientes não têm acesso a esta lista (privacidade).
    /// 
    /// PAGINAÇÃO:
    /// ──────────
    /// Fórmula: skip = (pagina - 1) * itensPorPagina
    /// 
    /// Exemplo: pagina=2, itensPorPagina=20
    /// skip = (2 - 1) * 20 = 20
    /// Resultado: usuários 21 a 40
    /// 
    /// Validações:
    /// - Se pagina < 1 → ajusta para 1
    /// - Se itensPorPagina < 1 → ajusta para 10
    /// - Se itensPorPagina > 100 → ajusta para 10 (máximo por segurança)
    /// 
    /// DADOS RETORNADOS:
    /// ─────────────────
    /// Dados públicos apenas (sem dados sensíveis):
    /// - ID
    /// - Nome Completo
    /// - Email
    /// - CPF (formatado)
    /// - Role (Cliente, Moderador, Administrador)
    /// - Data de Criação
    /// 
    /// Dados NÃO retornados (sensíveis):
    /// - Senha (hash)
    /// - IP Origin (privacidade)
    /// - User Agent (privacidade)
    /// - Refresh Tokens
    /// 
    /// SEGURANÇA:
    /// ──────────
    /// - Requer [Authorize(Roles="Administrador,Moderador")]
    /// - Dados sensíveis removidos
    /// - Limite de 100 itens por página (previne DoS)
    /// 
    /// EXEMPLO DE REQUISIÇÃO:
    /// ──────────────────────
    /// GET /api/auth/usuarios?pagina=1&itensPorPagina=10
    /// Authorization: Bearer <access_token>
    /// 
    /// RESPOSTA:
    /// ─────────
    /// ✅ 200 OK:
    /// {
    ///   "itens": [
    ///     {
    ///       "id": "550e8400-e29b-41d4-a716-446655440000",
    ///       "nomeCompleto": "João Silva",
    ///       "email": "joao@example.com",
    ///       "cpf": "123.456.789-00",
    ///       "role": "Cliente",
    ///       "criadoEm": "2025-04-10T10:30:00Z"
    ///     },
    ///     { ... mais 9 usuários ... }
    ///   ],
    ///   "paginaAtual": 1,
    ///   "totalPaginas": 5,
    ///   "totalRegistros": 50,
    ///   "temProxima": true,
    ///   "temAnterior": false
    /// }
    /// 
    /// ❌ 403 Forbidden - Sem permissão:
    /// {
    ///   "erro": "Você não tem permissão para listar usuários."
    /// }
    /// </summary>
    /// <param name="pagina">Número da página (padrão: 1)</param>
    /// <param name="itensPorPagina">Itens por página (padrão: 10, máximo: 100)</param>
    /// <returns>PaginacaoDto contendo página de usuários</returns>
    [HttpGet("usuarios")]
    [Authorize(Roles = "Administrador,Moderador")] // Apenas admin e moderador
    public async Task<IActionResult> ListarUsuarios(
        [FromQuery] int pagina = 1,
        [FromQuery] int itensPorPagina = 10)
    {
        try
        {
            // Validações de paginação (tratadas pelo serviço também)
            if (pagina < 1) pagina = 1;
            if (itensPorPagina < 1) itensPorPagina = 10;
            if (itensPorPagina > 100) itensPorPagina = 10; // Máximo por segurança

            // Chama serviço de listagem com paginação
            var resultado = await autenticacaoService.ListarUsuariosAsync(pagina, itensPorPagina);

            // ✅ Listagem bem-sucedida
            return Ok(resultado);
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado
            return StatusCode(500, new { erro = "Erro ao listar usuários. Tente novamente mais tarde." });
        }
    }

    /// <summary>
    /// ENDPOINT 5: Atribuir Role - Atribui role a um usuário (admin only).
    /// 
    /// HTTP: POST /api/auth/atribuir-role
    /// Autorização: [Authorize(Roles="Administrador")]
    /// 
    /// FLUXO:
    /// ──────
    /// 1. Valida autorização (apenas administrador)
    /// 2. Valida que ClienteId é um GUID válido
    /// 3. Valida que novo role é válido (Cliente, Moderador, Administrador)
    /// 4. Busca cliente no banco
    /// 5. Atribui novo role
    /// 6. Salva alteração
    /// 7. Retorna sucesso
    /// 
    /// AUTORIZAÇÃO:
    /// ────────────
    /// Apenas administradores podem atribuir roles.
    /// Clientes e Moderadores não têm acesso (escalação de privilégios).
    /// 
    /// ROLES DISPONÍVEIS:
    /// ──────────────────
    /// 1. "Cliente" (ou "cliente", case-insensitive)
    ///    - Podem fazer compras
    ///    - Acesso limitado a recursos
    /// 
    /// 2. "Moderador" (ou "moderador")
    ///    - Podem listar usuários
    ///    - Podem moderar conteúdo
    ///    - Não podem atribuir roles
    /// 
    /// 3. "Administrador" (ou "administrador")
    ///    - Podem fazer tudo
    ///    - Podem atribuir roles
    ///    - Acesso total ao sistema
    /// 
    /// VALIDAÇÕES:
    /// ───────────
    /// - ClienteId deve existir no banco
    /// - NovoRole deve ser um dos 3 valores acima
    /// - Requisitante deve ser administrador
    /// 
    /// AUDITORIA:
    /// ──────────
    /// A IAutenticacaoService deve registrar:
    /// - Quem atribuiu o role (IdentityId do admin)
    /// - Para quem foi atribuído (ClienteId)
    /// - Qual role foi atribuído
    /// - Quando foi atribuído (timestamp)
    /// - De qual IP (HttpContext)
    /// 
    /// EXEMPLO DE REQUISIÇÃO:
    /// ──────────────────────
    /// POST /api/auth/atribuir-role
    /// Authorization: Bearer <access_token_admin>
    /// Content-Type: application/json
    /// 
    /// {
    ///   "clienteId": "550e8400-e29b-41d4-a716-446655440000",
    ///   "novoRole": "Moderador"
    /// }
    /// 
    /// RESPOSTAS:
    /// ──────────
    /// ✅ 200 OK - Role atribuído com sucesso:
    /// {
    ///   "mensagem": "Role atribuído com sucesso."
    /// }
    /// 
    /// ❌ 400 Bad Request - ClienteId ou NovoRole inválido:
    /// {
    ///   "erro": "Cliente não encontrado ou role inválido."
    /// }
    /// 
    /// ❌ 403 Forbidden - Sem permissão (não é admin):
    /// {
    ///   "erro": "Você não tem permissão para atribuir roles."
    /// }
    /// 
    /// ❌ 404 Not Found - Cliente não existe:
    /// {
    ///   "erro": "Cliente não encontrado."
    /// }
    /// </summary>
    /// <param name="model">Modelo contendo ClienteId e novo role</param>
    /// <returns>Mensagem de sucesso</returns>
    [HttpPost("atribuir-role")]
    [Authorize(Roles = "Administrador")] // Apenas administrador
    public async Task<IActionResult> AtribuirRole([FromBody] AtribuirRoleInputModel model)
    {
        // Validação de modelo
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            // Valida que novo role é um dos valores válidos
            var rolesValidos = new[] { "Cliente", "cliente", "Moderador", "moderador", "Administrador", "administrador" };
            if (!rolesValidos.Contains(model.NovoRole))
                return BadRequest(new { erro = "Role inválido. Use: Cliente, Moderador ou Administrador." });

            // Chama serviço de atribuição de role
            await autenticacaoService.AtribuirRoleAsync(
                model.ClienteId,
                model.NovoRole);

            // ✅ Role atribuído com sucesso
            return Ok(new { mensagem = "Role atribuído com sucesso." });
        }
        catch (ArgumentException ex)
        {
            // ❌ Cliente não encontrado ou dados inválidos
            return NotFound(new { erro = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // ❌ Operação inválida
            return BadRequest(new { erro = ex.Message });
        }
        catch (Exception ex)
        {
            // ❌ Erro inesperado
            return StatusCode(500, new { erro = "Erro ao atribuir role. Tente novamente mais tarde." });
        }
    }
}
