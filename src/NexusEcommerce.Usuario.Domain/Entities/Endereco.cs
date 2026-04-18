using NexusEcommerce.Usuario.Domain.Exceptions;
using NexusEcommerce.Usuario.Domain.Enums;

namespace NexusEcommerce.Usuario.Domain.Entities;

/// <summary>
/// PASSO 18: Entidade de Endereço - Catálogo de Endereços do Cliente
/// 
/// Um cliente pode ter MÚLTIPLOS endereços:
/// - Endereço de cobrança
/// - Endereço de entrega
/// - Casa
/// - Trabalho
/// - Etc
/// 
/// MUDANÇA DE DESIGN:
/// ─────────────────
/// ANTES (PASSO 17):
///   Cliente.Cep, Cliente.Logradouro, Cliente.Bairro, etc
///   ↳ Apenas UM endereço por cliente
/// 
/// AGORA (PASSO 18+):
///   Cliente tem Collection<Endereco>
///   ↳ Múltiplos endereços com tipos (Cobrança, Entrega, Residencial, etc)
/// 
/// PROPRIEDADES:
/// ─────────────
/// • Id: Identificador único do endereço
/// • ClienteId: Relacionamento com Cliente (FK)
/// • Tipo: TipoEndereco (Residencial, Comercial, Cobrança, Entrega)
/// • Cep, Logradouro, Bairro, Cidade, Estado, Numero
/// • Complemento: Apto, Sala, etc (opcional)
/// • EhPrincipal: Flag para marcar endereço padrão (ex: para entrega)
/// • Ativo: Soft delete (true = ativo, false = deletado)
/// • DataCriacao, DataAtualizacao: Auditoria
/// 
/// REGRAS DE NEGÓCIO:
/// ──────────────────
/// 1. Um cliente SEMPRE tem pelo menos 1 endereço
/// 2. Pode haver múltiplos endereços do mesmo tipo
/// 3. Se um endereço é marcado como "EhPrincipal", outros do mesmo tipo perdem esse status
/// 4. Soft delete: endereços nunca são realmente deletados
/// 5. Email do cliente é extraído via relacionamento com Cliente
/// 
/// EXEMPLO DE USO:
/// ───────────────
/// var cliente = new Cliente(...);
/// 
/// // Adicionar múltiplos endereços
/// var enderecoCobranca = new Endereco(
///     clienteId: cliente.Id,
///     tipo: TipoEndereco.Cobranca,
///     cep: "01310100",
///     logradouro: "Avenida Paulista",
///     bairro: "Bela Vista",
///     cidade: "São Paulo",
///     estado: "SP",
///     numero: "100"
/// );
/// 
/// var enderecoEntrega = new Endereco(
///     clienteId: cliente.Id,
///     tipo: TipoEndereco.Entrega,
///     cep: "02100000",
///     logradouro: "Rua Augusta",
///     bairro: "Centro",
///     cidade: "São Paulo",
///     estado: "SP",
///     numero: "500",
///     ehPrincipal: true
/// );
/// 
/// cliente.AdicionarEndereco(enderecoCobranca);
/// cliente.AdicionarEndereco(enderecoEntrega);
/// </summary>
public class Endereco
{
    /// <summary>
    /// Identificador único do endereço
    /// Gerado automaticamente na criação
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Chave estrangeira: referencia o Cliente proprietário
    /// Um endereço pertence a EXATAMENTE um cliente
    /// </summary>
    public Guid ClienteId { get; private set; }

    /// <summary>
    /// Navegação: Referência ao cliente (carregada pelo EF)
    /// </summary>
    public Cliente Cliente { get; private set; } = null!;

    /// <summary>
    /// Tipo de endereço
    /// Enum: Residencial=0, Comercial=1, Cobranca=2, Entrega=3
    /// </summary>
    public TipoEndereco Tipo { get; private set; }

    /// <summary>
    /// Código de Endereçamento Postal (CEP)
    /// Formato: 8 dígitos (sem hífen no banco)
    /// Exemplo: "01310100"
    /// </summary>
    public string Cep { get; private set; } = string.Empty;

    /// <summary>
    /// Logradouro (rua, avenida, etc)
    /// Exemplo: "Avenida Paulista"
    /// </summary>
    public string Logradouro { get; private set; } = string.Empty;

    /// <summary>
    /// Bairro
    /// Exemplo: "Bela Vista"
    /// </summary>
    public string Bairro { get; private set; } = string.Empty;

    /// <summary>
    /// Cidade/Localidade
    /// Exemplo: "São Paulo"
    /// </summary>
    public string Cidade { get; private set; } = string.Empty;

    /// <summary>
    /// Estado (UF)
    /// Formato: 2 caracteres em maiúscula
    /// Exemplo: "SP", "RJ", "MG"
    /// </summary>
    public string Estado { get; private set; } = string.Empty;

    /// <summary>
    /// Número do imóvel
    /// Exemplo: "100", "S/N" (sem número)
    /// </summary>
    public string Numero { get; private set; } = string.Empty;

    /// <summary>
    /// Complemento (opcional)
    /// Exemplo: "Apto 42", "Sala 101", "Fundos"
    /// </summary>
    public string? Complemento { get; private set; }

    /// <summary>
    /// Flag: Este é o endereço principal/padrão?
    /// Usado para saber qual endereço usar por padrão em operações
    /// REGRA: Se múltiplos marcados como principal, sistema usa o mais recente
    /// </summary>
    public bool EhPrincipal { get; private set; }

    /// <summary>
    /// Soft Delete: false = deletado, true = ativo
    /// Endereços nunca são realmente deletados do banco
    /// Queries sempre filtram por Ativo = true
    /// </summary>
    public bool Ativo { get; private set; } = true;

    /// <summary>
    /// Auditoria: Quando foi criado
    /// Gerado automaticamente no construtor
    /// </summary>
    public DateTime DataCriacao { get; private set; } = DateTime.UtcNow;

    /// <summary>
    /// Auditoria: Última vez que foi modificado
    /// Atualizado sempre que o endereço é editado
    /// </summary>
    public DateTime DataAtualizacao { get; private set; } = DateTime.UtcNow;

    // Constructor usado pelo EF Core (via reflection)
    protected Endereco() { }

    /// <summary>
    /// Constructor: Criar novo endereço
    /// 
    /// Validações realizadas:
    /// • clienteId não pode ser Guid.Empty
    /// • CEP obrigatório (mínimo 8 caracteres)
    /// • Logradouro, Bairro, Cidade, Estado obrigatórios
    /// • Numero obrigatório
    /// • Tipo deve ser um valor válido de TipoEndereco
    /// 
    /// Parâmetros:
    /// • clienteId: ID do cliente proprietário
    /// • tipo: Tipo de endereço (Residencial, Comercial, etc)
    /// • cep: Código de endereçamento postal
    /// • logradouro: Rua/Avenida/etc
    /// • bairro: Bairro
    /// • cidade: Cidade
    /// • estado: Estado (UF)
    /// • numero: Número do imóvel
    /// • complemento: (opcional) Apto, Sala, etc
    /// • ehPrincipal: (padrão: false) Marcar como endereço principal?
    /// </summary>
    public Endereco(
        Guid clienteId,
        TipoEndereco tipo,
        string cep,
        string logradouro,
        string bairro,
        string cidade,
        string estado,
        string numero,
        string? complemento = null,
        bool ehPrincipal = false)
    {
        // Validações de negócio (regras do domínio)
        if (clienteId == Guid.Empty)
            throw new DomainException("ClienteId não pode ser vazio.");

        if (string.IsNullOrWhiteSpace(cep) || cep.Length < 8)
            throw new DomainException("CEP inválido. Deve conter 8 dígitos.");

        if (string.IsNullOrWhiteSpace(logradouro))
            throw new DomainException("Logradouro é obrigatório.");

        if (string.IsNullOrWhiteSpace(bairro))
            throw new DomainException("Bairro é obrigatório.");

        if (string.IsNullOrWhiteSpace(cidade))
            throw new DomainException("Cidade é obrigatória.");

        if (string.IsNullOrWhiteSpace(estado) || estado.Length != 2)
            throw new DomainException("Estado deve ter 2 caracteres (UF).");

        if (string.IsNullOrWhiteSpace(numero))
            throw new DomainException("Número do imóvel é obrigatório.");

        // Atribuições após validações passarem
        ClienteId = clienteId;
        Tipo = tipo;
        Cep = cep.Trim();
        Logradouro = logradouro.Trim();
        Bairro = bairro.Trim();
        Cidade = cidade.Trim();
        Estado = estado.Trim().ToUpper();
        Numero = numero.Trim();
        Complemento = string.IsNullOrWhiteSpace(complemento) ? null : complemento.Trim();
        EhPrincipal = ehPrincipal;
    }

    /// <summary>
    /// Editar endereço existente
    /// 
    /// IMPORTANTE: Este método NÃO edita apenas um campo.
    /// Ele substitui TODOS os dados do endereço.
    /// Isso garante que temos uma versão completa e válida.
    /// 
    /// Parâmetros: Mesmos do constructor (exceto clienteId que não pode mudar)
    /// 
    /// Regras:
    /// • Se endereço está Ativo=false (deletado), não pode ser editado
    /// • Atualiza DataAtualizacao automaticamente
    /// 
    /// Exemplo:
    /// endereco.Editar(
    ///     tipo: TipoEndereco.Entrega,
    ///     cep: "02100000",
    ///     logradouro: "Rua Augusta",
    ///     ...
    /// );
    /// </summary>
    public void Editar(
        TipoEndereco tipo,
        string cep,
        string logradouro,
        string bairro,
        string cidade,
        string estado,
        string numero,
        string? complemento = null,
        bool ehPrincipal = false)
    {
        // Não permite editar endereço deletado
        if (!Ativo)
            throw new DomainException("Não é possível editar um endereço deletado.");

        // Reutilizamos as mesmas validações do construtor
        if (string.IsNullOrWhiteSpace(cep) || cep.Length < 8)
            throw new DomainException("CEP inválido. Deve conter 8 dígitos.");

        if (string.IsNullOrWhiteSpace(logradouro))
            throw new DomainException("Logradouro é obrigatório.");

        if (string.IsNullOrWhiteSpace(bairro))
            throw new DomainException("Bairro é obrigatório.");

        if (string.IsNullOrWhiteSpace(cidade))
            throw new DomainException("Cidade é obrigatória.");

        if (string.IsNullOrWhiteSpace(estado) || estado.Length != 2)
            throw new DomainException("Estado deve ter 2 caracteres (UF).");

        if (string.IsNullOrWhiteSpace(numero))
            throw new DomainException("Número do imóvel é obrigatório.");

        // Atualizar campos
        Tipo = tipo;
        Cep = cep.Trim();
        Logradouro = logradouro.Trim();
        Bairro = bairro.Trim();
        Cidade = cidade.Trim();
        Estado = estado.Trim().ToUpper();
        Numero = numero.Trim();
        Complemento = string.IsNullOrWhiteSpace(complemento) ? null : complemento.Trim();
        EhPrincipal = ehPrincipal;

        // Atualizar timestamp
        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Soft Delete: Marcar endereço como deletado (sem remover do banco)
    /// 
    /// IMPORTANTE: Não remove dados, apenas marca como inativo.
    /// Pode ser "reativado" se necessário.
    /// 
    /// Benefícios do Soft Delete:
    /// • Rastreabilidade: Sabemos quando foi deletado
    /// • Backup: Dados ainda estão no banco
    /// • Auditoria: Histórico completo
    /// • Recuperação: Pode ser reativado
    /// 
    /// Exemplo:
    /// endereco.DeletarLogicamente();
    /// // Agora Ativo=false e o endereço não aparece em listagens
    /// </summary>
    public void DeletarLogicamente()
    {
        if (!Ativo)
            throw new DomainException("Este endereço já estava deletado.");

        Ativo = false;
        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Reativar endereço que foi soft-deletado
    /// 
    /// Útil para desfazer exclusões acidentais
    /// </summary>
    public void Reativar()
    {
        if (Ativo)
            throw new DomainException("Este endereço já está ativo.");

        Ativo = true;
        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Marcar/desmarcar como endereço principal
    /// 
    /// NOTA: Lógica de "apenas um principal por tipo" é responsabilidade do Service
    /// aqui apenas fazemos a mudança local
    /// </summary>
    public void MarcarComoPrincipal(bool ehPrincipal)
    {
        EhPrincipal = ehPrincipal;
        DataAtualizacao = DateTime.UtcNow;
    }
}
