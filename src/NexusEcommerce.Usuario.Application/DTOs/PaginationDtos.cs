namespace NexusEcommerce.Usuario.Application.DTOs;

/// <summary>
/// PASSO 23: DTO para listar cliente (versão simplificada)
/// 
/// Usado em paginações e listas para não retornar todos os dados
/// Economiza tráfego de rede retornando apenas campos essenciais
/// 
/// Diferença de ClienteResponseDto:
/// - ClienteResponseDto: Todos os dados (nome, email, cpf, role, etc)
/// - ClienteListaDto: Apenas dados essenciais (id, nome, email, data)
/// 
/// EXEMPLO:
/// Listar 100 clientes:
/// • ClienteResponseDto × 100 = muito tráfego de rede
/// • ClienteListaDto × 100 = tráfego otimizado
/// </summary>
public record ClienteListaDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string CpfFormatado,
    string Role,
    bool Ativo,
    DateTime DataCriacao,
    DateTime DataAtualizacao
);

/// <summary>
/// PASSO 23: Resposta paginada genérica
/// 
/// Usada em qualquer query que retorna múltiplos registros com paginação
/// 
/// EXEMPLO:
/// ```csharp
/// var resultado = new PaginatedResponse<ClienteListaDto>
/// {
///     Items = new List<ClienteListaDto> { ... },  // 20 clientes
///     TotalCount = 150,                            // Total no banco
///     PageNumber = 1,
///     PageSize = 20,
///     TotalPages = 8  // (150 + 20 - 1) / 20 = 8
/// };
/// ```
/// 
/// CÁLCULOS:
/// - TotalPages = (TotalCount + PageSize - 1) / PageSize
///   Divisão "para cima" para garantir última página mesmo com poucos registros
/// 
/// - HasNextPage = PageNumber < TotalPages
/// - HasPreviousPage = PageNumber > 1
/// 
/// JSON RETORNADO:
/// ```json
/// {
///   "items": [ ... ],
///   "totalCount": 150,
///   "pageNumber": 1,
///   "pageSize": 20,
///   "totalPages": 8,
///   "hasNextPage": true,
///   "hasPreviousPage": false
/// }
/// ```
/// </summary>
public record PaginatedResponse<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages
) where T : class
{
    /// <summary>
    /// Há próxima página?
    /// </summary>
    public bool HasNextPage => PageNumber < TotalPages;

    /// <summary>
    /// Há página anterior?
    /// </summary>
    public bool HasPreviousPage => PageNumber > 1;
}

/// <summary>
/// PASSO 26: Resultado de busca
/// 
/// Quando fazer busca, pode ser útil retornar informações adicionais:
/// - Quantidade de resultados encontrados
/// - Termo que foi buscado
/// - Tempo de busca (opcional)
/// 
/// Exemplo:
/// GET /api/clientes/buscar?termo=João&page=1&pageSize=20
/// 
/// Retorno:
/// ```json
/// {
///   "termo": "João",
///   "totalEncontrados": 45,
///   "resultado": { ... (PaginatedResponse) ... }
/// }
/// ```
/// </summary>
public record ResultadoBuscaDto<T>(
    string Termo,
    int TotalEncontrados,
    PaginatedResponse<T> Resultado
) where T : class;

/// <summary>
/// PASSO 25: Resposta ao deletar cliente
/// 
/// Confirma a deleção com informações úteis
/// </summary>
public record DeletarClienteResponseDto(
    bool Sucesso,
    string Mensagem,
    DateTime DataDeleção,
    Guid ClienteId
);
