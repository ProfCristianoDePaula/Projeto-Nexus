using NexusEcommerce.Usuario.Application.DTOs;

namespace NexusEcommerce.Usuario.Application.Interfaces;

/// <summary>
/// Orquestra o fluxo de criação e gestão de clientes.
/// 
/// Responsabilidades:
/// - Criar novos clientes com perfil completo
/// - Recuperar clientes por identificadores (IdentityId, Email)
/// - Garantir que operações de cliente sejam consistentes com o banco de dados
/// 
/// Padrão: Todos os métodos são assincronos (Task-based) para operações de I/O
/// Convenção de Nomes: Métodos que buscam por campo específico usam padrão ObterPor{Campo}
/// </summary>
public interface IClienteService
{
    /// <summary>
    /// Cria um novo cliente com os dados de perfil fornecidos.
    /// 
    /// Fluxo:
    /// 1. Recebe identityId (referência ao usuário do Identity)
    /// 2. Recebe email já validado (vem do Identity)
    /// 3. Recebe dados complementares via CompletarPerfilDto (nome, cpf, endereço)
    /// 4. Cria instância de Cliente com Role padrão = Cliente
    /// 5. Persiste no banco de dados
    /// 6. Retorna ClienteResponseDto com dados do cliente criado
    /// 
    /// Segurança: Email e IdentityId são provenientes do Identity, já validados
    /// 
    /// Retorno: ClienteResponseDto com dados do novo cliente criado
    /// </summary>
    Task<ClienteResponseDto> CriarClienteAsync(
        string identityId,
        string email,
        CompletarPerfilDto dto);

    /// <summary>
    /// Busca um cliente pelo seu IdentityId (identificador do ASP.NET Identity).
    /// 
    /// Casos de Uso:
    /// - Após login bem-sucedido: recuperar dados completos do cliente
    /// - Durante renovação de token (refresh): validar que cliente ainda existe
    /// - Verificações de autorização: confirmar identidade do cliente
    /// 
    /// Parâmetro identityId: String identificadora do IdentityUser (fornecida pelo Identity)
    /// 
    /// Retorno: 
    /// - ClienteResponseDto contendo dados do cliente (nome, email, role, etc) se encontrado
    /// - null se nenhum cliente está associado a esse IdentityId
    /// 
    /// Observação: Retorno nullable permite diferenciar "não encontrado" de "erro"
    /// </summary>
    Task<ClienteResponseDto?> ObterPorIdentityIdAsync(string identityId);

    /// <summary>
    /// Busca um cliente pelo seu email.
    /// 
    /// Casos de Uso:
    /// - Durante login: verificar se email existe no sistema
    /// - Antes de criar novo cliente: validar email ainda não foi cadastrado
    /// - Recuperação de informações do cliente: busca por email
    /// 
    /// Parâmetro email: Email do cliente (deve estar normalizado em minúsculas)
    /// 
    /// Retorno:
    /// - ClienteResponseDto contendo dados do cliente se encontrado
    /// - null se nenhum cliente possui esse email
    /// 
    /// Observação: Implementação deve considerar case-insensitive para email
    /// (emails 'teste@domain.com' e 'TESTE@DOMAIN.COM' são iguais)
    /// </summary>
    Task<ClienteResponseDto?> ObterPorEmailAsync(string email);

    /// <summary>
    /// PASSO 21: Obter cliente por ID
    /// 
    /// Busca um cliente pelo seu identificador único (Guid)
    /// 
    /// Casos de Uso:
    /// - GET /api/clientes/{id}: Obter dados completos do cliente
    /// - Verificações de autorização: confirmar cliente existe antes de autorizar ação
    /// 
    /// Parâmetro clienteId: Guid único do cliente na aplicação
    /// 
    /// Retorno:
    /// - ClienteResponseDto completo com dados do cliente se encontrado
    /// - null se cliente não existe ou foi deletado (soft delete)
    /// 
    /// IMPORTANTE: Retorna null se Cliente.Ativo = false (soft delete)
    /// Isso é automático pelo QueryFilter em ClienteConfiguration
    /// </summary>
    Task<ClienteResponseDto?> ObterPorIdAsync(Guid clienteId);

    /// <summary>
    /// PASSO 23: Listar clientes com paginação
    /// 
    /// Retorna lista paginada de clientes ativos (Ativo = true)
    /// Ordenados por DataCriacao decrescente (mais novos primeiro)
    /// 
    /// Parâmetros:
    /// - pageNumber: Número da página (1-based: primeira página é 1, não 0)
    /// - pageSize: Quantidade de registros por página (ex: 10, 20, 50)
    /// 
    /// Retorno: PaginatedResponse<ClienteListaDto> contendo:
    /// - Items: Lista de clientes da página atual
    /// - TotalCount: Total de clientes no banco
    /// - PageNumber: Página solicitada
    /// - PageSize: Registros por página
    /// - TotalPages: Total de páginas
    /// 
    /// VALIDAÇÃO:
    /// - pageNumber >= 1 (caso contrário, lança ArgumentException)
    /// - pageSize >= 1 e <= 100 (limite máximo por segurança)
    /// 
    /// EXEMPLO DE USO:
    /// var result = await clienteService.ListarComPaginacaoAsync(1, 20);
    /// // Retorna primeira página com 20 clientes
    /// 
    /// // No Controller:
    /// GET /api/clientes?page=1&pageSize=20
    /// </summary>
    Task<PaginatedResponse<ClienteListaDto>> ListarComPaginacaoAsync(int pageNumber, int pageSize);

    /// <summary>
    /// PASSO 24: Editar cliente
    /// 
    /// Atualiza apenas o nome do cliente. Email é IMUTÁVEL após criação.
    /// 
    /// NÃO permite editar:
    /// - CPF (imutável por Lei)
    /// - Email (imutável por segurança - linkado ao JWT Token)
    /// - IdentityId (ligado ao Identity)
    /// - Id (chave primária)
    /// 
    /// Parâmetros:
    /// - clienteId: ID do cliente a editar
    /// - nomeCompleto: Novo nome completo
    /// 
    /// Retorno: ClienteResponseDto com dados atualizados
    /// 
    /// Exceções:
    /// - ArgumentException: Se clienteId não existe
    /// - DomainException: Se dados inválidos (nome vazio)
    /// - InvalidOperationException: Se cliente foi deletado (Ativo = false)
    /// </summary>
    Task<ClienteResponseDto> EditarAsync(Guid clienteId, string nomeCompleto);

    /// <summary>
    /// PASSO 25: Soft delete de cliente
    /// 
    /// Marca cliente como deletado (Ativo = false) sem remover do banco
    /// 
    /// IMPORTANTE: Também marca todos os endereços como deletados
    /// 
    /// Benefícios:
    /// - Auditoria: Dados preservados para investigação
    /// - Recuperação: Pode ser reativado se necessário
    /// - Segurança: Não perde histórico de pedidos
    /// 
    /// Parâmetro clienteId: ID do cliente a deletar
    /// 
    /// Retorno: void (apenas confirma sucesso ou lança exceção)
    /// 
    /// Exceções:
    /// - ArgumentException: Se clienteId não existe
    /// - InvalidOperationException: Se cliente já estava deletado
    /// 
    /// EXEMPLO:
    /// await clienteService.DeletarClienteAsync(clienteId);
    /// // Agora cliente.Ativo = false
    /// // Não aparece em ListarComPaginacaoAsync() mais
    /// </summary>
    Task DeletarClienteAsync(Guid clienteId);

    /// <summary>
    /// PASSO 26: Buscar clientes por termo em múltiplos campos
    /// 
    /// Realiza busca full-text em:
    /// - NomeCompleto
    /// - Email
    /// - Endereços (Logradouro, Bairro, Cidade, UF)
    /// 
    /// Apenas clientes ativos (Ativo = true) são retornados
    /// 
    /// Parâmetros:
    /// - termo: String de busca (case-insensitive)
    /// - pageNumber: Página (1-based)
    /// - pageSize: Registros por página
    /// 
    /// Retorno: PaginatedResponse<ClienteListaDto> com resultados paginados
    /// 
    /// NOTA: Para buscar por CPF, use BuscarPorCpfAsync
    /// 
    /// EXEMPLO:
    /// // Buscar clientes que contenham "João" em nome
    /// var resultado = await clienteService.BuscarAsync("João", 1, 20);
    /// 
    /// // Buscar por email
    /// var resultado = await clienteService.BuscarAsync("test@example.com", 1, 10);
    /// 
    /// // Buscar por endereço
    /// var resultado = await clienteService.BuscarAsync("São Paulo", 1, 10);
    /// </summary>
    Task<PaginatedResponse<ClienteListaDto>> BuscarAsync(string termo, int pageNumber, int pageSize);

    /// <summary>
    /// PASSO 26B: Buscar cliente por CPF exato
    /// 
    /// Realiza busca exata por CPF (não parcial como BuscarAsync)
    /// 
    /// Apenas clientes ativos (Ativo = true) são retornados
    /// 
    /// O CPF é normalizado automaticamente (remove . e -)
    /// 
    /// Parâmetros:
    /// - cpf: String do CPF a buscar (formato: "123.456.789-00" ou "12345678900")
    /// - pageNumber: Página (1-based)
    /// - pageSize: Registros por página
    /// 
    /// Retorno: PaginatedResponse<ClienteListaDto> com resultado
    /// 
    /// EXEMPLO:
    /// // Buscar por CPF formatado
    /// var resultado = await clienteService.BuscarPorCpfAsync("123.456.789-00", 1, 10);
    /// 
    /// // Buscar por CPF sem formatação
    /// var resultado = await clienteService.BuscarPorCpfAsync("12345678900", 1, 10);
    /// </summary>
    Task<PaginatedResponse<ClienteListaDto>> BuscarPorCpfAsync(string cpf, int pageNumber, int pageSize);

    // ====================================================================
    // PASSO 29+: Catálogo de Endereços
    // ====================================================================

    /// <summary>
    /// PASSO 29: Adicionar novo endereço ao catálogo do cliente
    /// 
    /// Reutiliza a mesma lógica de busca de CEP do cadastro de cliente:
    /// 1. Busca CEP automaticamente via ViaCEP
    /// 2. Se encontrado: completa os dados (Logradouro, Bairro, Cidade, Estado)
    /// 3. Se não encontrado: libera preenchimento manual dos dados
    /// 
    /// FLUXO:
    /// - Se dados manuais necessários mas não preenchidos → 400 Bad Request
    /// - Se CEP encontrado → usa dados do ViaCEP
    /// - Se CEP não encontrado e dados manuais OK → usa dados manuais
    /// 
    /// IMPORTANTE:
    /// - Endereço é adicionado à collection Cliente.Enderecos
    /// - Se EhPrincipal=true, outros do mesmo tipo perdem esse status
    /// - Retorna EnderecoResponseDto com dados do novo endereço
    /// 
    /// Parâmetros:
    /// - clienteId: ID do cliente proprietário
    /// - request: CriarEnderecoRequestDto com dados do endereço
    /// 
    /// Retorno: EnderecoResponseDto com dados do novo endereço criado
    /// 
    /// Exceções:
    /// - ArgumentException: Se clienteId não existe
    /// - DomainException: Se dados inválidos ou CEP inválido
    /// - InvalidOperationException: Se cliente foi deletado
    /// </summary>
    Task<EnderecoResponseDto> AdicionarEnderecoAsync(Guid clienteId, CriarEnderecoRequestDto request);

    /// <summary>
    /// PASSO 29B: Listar endereços do cliente
    /// 
    /// Retorna todos os endereços ativos do cliente (Ativo = true)
    /// Incluindo informação de qual é o principal
    /// 
    /// Parâmetros:
    /// - clienteId: ID do cliente
    /// - tipo: (opcional) Filtrar por tipo específico de endereço
    /// 
    /// Retorno: Lista de EnderecoResponseDto com lista de endereços
    /// </summary>
    Task<List<EnderecoResponseDto>> ListarEnderecosAsync(Guid clienteId, int? tipo = null);

    /// <summary>
    /// PASSO 29C: Obter endereço principal do cliente
    /// 
    /// Retorna o endereço marcado como principal (EhPrincipal=true)
    /// 
    /// Parâmetro clienteId: ID do cliente
    /// 
    /// Retorno:
    /// - EnderecoResponseDto se encontrado um endereço marcado como principal
    /// - null se nenhum endereço está marcado como principal
    /// </summary>
    Task<EnderecoResponseDto?> ObterEnderecoPrincipalAsync(Guid clienteId);

    /// <summary>
    /// PASSO 29D: Atualizar endereço existente
    /// 
    /// Edita um endereço já cadastrado
    /// Reutiliza mesma lógica de ViaCEP para busca automática
    /// 
    /// Parâmetros:
    /// - enderecoId: ID do endereço a editar
    /// - request: EditarEnderecoRequestDto com novos dados
    /// 
    /// Retorno: EnderecoResponseDto com dados atualizados
    /// </summary>
    Task<EnderecoResponseDto> AtualizarEnderecoAsync(Guid enderecoId, EditarEnderecoRequestDto request);

    /// <summary>
    /// PASSO 29E: Deletar endereço (soft delete)
    /// 
    /// Marca endereço como deletado (Ativo=false) sem remover do banco
    /// 
    /// Parâmetro enderecoId: ID do endereço a deletar
    /// 
    /// Retorno: void
    /// </summary>
    Task DeletarEnderecoAsync(Guid enderecoId);
}