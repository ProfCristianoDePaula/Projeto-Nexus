namespace NexusEcommerce.Usuario.Domain.Enums;

/// <summary>
/// PASSO 18: Enum - Tipos de Endereço
/// 
/// Um cliente pode ter múltiplos endereços de diferentes TIPOS.
/// Este enum enumera os tipos suportados pelo sistema.
/// 
/// EXEMPLO DE USO:
/// ───────────────
/// • Um cliente pode ter:
///   - 1 endereço Residencial (sua casa)
///   - 1 endereço Comercial (seu trabalho)
///   - 1 endereço de Cobrança (para fatura)
///   - 2 endereços de Entrega (casa e apartamento)
/// 
/// COMO USAR NO CÓDIGO:
/// ────────────────────
/// var endereco = new Endereco(
///     clienteId,
///     tipo: TipoEndereco.Residencial,
///     ...
/// );
/// 
/// // Filtrar apenas endereços de entrega
/// var enderecosEntrega = cliente.Enderecos
///     .Where(e => e.Tipo == TipoEndereco.Entrega && e.Ativo)
///     .ToList();
/// </summary>
public enum TipoEndereco
{
    /// <summary>
    /// Endereço residencial (casa, apartamento)
    /// Valor: 0
    /// </summary>
    Residencial = 0,

    /// <summary>
    /// Endereço comercial (escritório, loja)
    /// Valor: 1
    /// </summary>
    Comercial = 1,

    /// <summary>
    /// Endereço para cobrança (faturas, nota fiscal)
    /// Valor: 2
    /// </summary>
    Cobranca = 2,

    /// <summary>
    /// Endereço para entrega (principal)
    /// Valor: 3
    /// </summary>
    Entrega = 3,

    /// <summary>
    /// Outro tipo de endereço não categorizado acima
    /// Valor: 4
    /// </summary>
    Outro = 4
}
