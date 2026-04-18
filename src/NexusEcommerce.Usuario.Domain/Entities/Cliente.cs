using NexusEcommerce.Usuario.Domain.ValueObjects;
using NexusEcommerce.Usuario.Domain.Exceptions;
using NexusEcommerce.Usuario.Domain.Enums;

namespace NexusEcommerce.Usuario.Domain.Entities;

/// <summary>
/// PASSO 18+: Cliente com Catálogo de Endereços
/// 
/// EVOLUÇÃO DO DESIGN:
/// ──────────────────
/// PASSO 16-17: Cliente.Cep, Cliente.Logradouro, etc (um endereço por cliente)
/// PASSO 18+:   Cliente.Enderecos (Collection<Endereco>) - múltiplos endereços
/// 
/// NOVAS FUNCIONALIDADES:
/// ─────────────────────
/// • Catálogo de endereços (cobrança, entrega, residencial, comercial)
/// • Soft delete para clientes (campo Ativo)
/// • Auditoria com DataCriacao e DataAtualizacao
/// • Collection lazy-loadable de endereços
/// 
/// BACKWARD COMPATIBILITY:
/// ──────────────────────
/// Os campos antigos (Cep, Logradouro, etc) ainda existem para compatibilidade
/// mas não devem ser usados em novo código - use a Collection Enderecos ao invés
/// 
/// EXEMPLO DE MIGRAÇÃO:
/// ────────────────────
/// ANTES: cliente.Cep, cliente.Logradouro, etc
/// AGORA: cliente.Enderecos.FirstOrDefault(e => e.Ativo)?.Cep
/// 
/// O EF Core se encarrega de manter ambos em sincronismo
/// (se necessário adicionar uma migration para separar dados)
/// </summary>
public class Cliente
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string IdentityId { get; private set; } = string.Empty;
    public string NomeCompleto { get; private set; } = string.Empty;
    public Cpf Cpf { get; private set; } = null!;
    public string Email { get; private set; } = string.Empty;

    /// <summary>
    /// Papel (role) do usuário no sistema.
    /// 
    /// Valores possíveis:
    /// - UserRole.Cliente = 0 (padrão para novo usuário)
    /// - UserRole.Moderador = 1 (gerenciador de conteúdo)
    /// - UserRole.Administrador = 2 (admin do sistema)
    /// 
    /// Inicialização: Todo novo cliente começa como "Cliente"
    /// 
    /// Como mudar: Apenas através do método AtribuirRole()
    /// Nunca diretamente por: cliente.Role = ...
    /// 
    /// Por que? Para garantir validações de negócio
    /// </summary>
    public UserRole Role { get; private set; } = UserRole.Cliente;

    // Endereço agrupado (DEPRECATED - manter para compatibilidade)
    // NOVO: Usar collection Enderecos ao invés
    public string? Cep { get; private set; }
    public string? Logradouro { get; private set; }
    public string? Bairro { get; private set; }
    public string? Cidade { get; private set; }
    public string? Estado { get; private set; }
    public string? NumeroEndereco { get; private set; }

    /// <summary>
    /// PASSO 18: Catálogo de Endereços
    /// 
    /// Um cliente pode ter múltiplos endereços de diferentes tipos:
    /// • Residencial (casa)
    /// • Comercial (trabalho)
    /// • Cobrança (para notas fiscais)
    /// • Entrega (para pedidos)
    /// • Outro
    /// 
    /// CARREGAMENTO:
    /// • Lazy Loading: Carregado sob demanda
    /// • Include: Carregue explicitamente quando necessário
    /// 
    /// EXEMPLO:
    /// var cliente = await context.Clientes
    ///     .Include(c => c.Enderecos)
    ///     .FirstOrDefaultAsync(c => c.Id == clienteId);
    /// 
    /// foreach (var endereco in cliente.Enderecos)
    /// {
    ///     if (endereco.Ativo)
    ///         Console.WriteLine($"{endereco.Tipo}: {endereco.Logradouro}");
    /// }
    /// </summary>
    public ICollection<Endereco> Enderecos { get; private set; } = new List<Endereco>();

    /// <summary>
    /// PASSO 25: Soft Delete para Cliente
    /// 
    /// true = cliente ativo e pode fazer pedidos
    /// false = cliente deletado (logicamente) - nunca mais pode fazer pedidos
    /// 
    /// IMPORTANTE: Quando um cliente é deletado:
    /// • Seus endereços também são marcados como Ativo=false
    /// • Histórico de pedidos é mantido (para auditoria)
    /// • Conta no Identity continua existindo (apenas marcada como deletada aqui)
    /// </summary>
    public bool Ativo { get; private set; } = true;

    /// <summary>
    /// Auditoria: Quando o cliente foi criado
    /// Preenchido automaticamente no construtor
    /// Imutável após criação
    /// </summary>
    public DateTime DataCriacao { get; private set; } = DateTime.UtcNow;

    /// <summary>
    /// Auditoria: Última vez que o cliente foi modificado
    /// Atualizado sempre que qualquer propriedade muda
    /// Importante para saber quando ocorreu última edição
    /// </summary>
    public DateTime DataAtualizacao { get; private set; } = DateTime.UtcNow;

    protected Cliente() { }

    public Cliente(string identityId, string nomeCompleto, string cpf, string email)
    {
        // Validação de negócio no domínio
        if (!email.Contains('@')) throw new DomainException("E-mail com formato inválido.");

        ArgumentNullException.ThrowIfNullOrWhiteSpace(identityId);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(nomeCompleto);

        IdentityId = identityId;
        NomeCompleto = nomeCompleto;
        Email = email.ToLower().Trim();
        Cpf = new Cpf(cpf);
    }

    public void AtribuirEndereco(
        string cep, string logradouro, string bairro,
        string cidade, string estado, string numero)
    {
        // Regra: Não se atribui endereço se o CEP for inválido
        if (string.IsNullOrWhiteSpace(cep) || cep.Length < 8)
            throw new DomainException("CEP inválido para atribuição de endereço.");

        Cep = cep;
        Logradouro = logradouro;
        Bairro = bairro;
        Cidade = cidade;
        Estado = estado;
        NumeroEndereco = numero;
    }

    /// <summary>
    /// Atribui um novo role (papel) ao usuário.
    /// 
    /// Este método encapsula a lógica de negócio para mudar o role de um usuário.
    /// Ele garante que apenas valores válidos sejam atribuídos e que nenhuma
    /// operação redundante seja realizada.
    /// 
    /// IMPORTANTE: Este é um exemplo de **Domain-Driven Design (DDD)**
    /// As regras de negócio estão no DOMÍNIO, não na camada de aplicação.
    /// Assim, não importa quem chamar este método (controller, service, etc),
    /// as validações sempre serão respeitadas.
    /// 
    /// Parâmetro:
    /// - novaRole: O novo papel a atribuir (Cliente, Moderador ou Administrador)
    /// 
    /// Exceções:
    /// - DomainException: Se o usuário já possui este role
    /// 
    /// Exemplo de uso:
    /// try
    /// {
    ///     cliente.AtribuirRole(UserRole.Moderador);
    ///     // Sucesso - role alterado de Cliente para Moderador
    /// }
    /// catch (DomainException ex)
    /// {
    ///     // Erro - usuário já era Moderador
    ///     Console.WriteLine(ex.Message);
    /// }
    /// </summary>
    /// <param name="novaRole">O novo role a atribuir ao usuário</param>
    /// <exception cref="DomainException">Se o usuário já possui este role</exception>
    public void AtribuirRole(UserRole novaRole)
    {
        // Validação 1: Verificar se o novo role é diferente do role atual
        // Isso evita operações desnecessárias (idempotência)
        // 
        // Exemplo:
        //   - Se cliente.Role = Cliente (0)
        //   - E tentarmos atribuir Cliente (0) novamente
        //   - Devemos rejeitar porque não há mudança real
        if (novaRole == Role)
            throw new DomainException($"O usuário já possui o role {novaRole}.");

        // Se passou na validação, podemos atribuir o novo role
        // Agora cliente.Role = novaRole (que é diferente do role anterior)
        Role = novaRole;

        // Auditoria: Marcar como modificado
        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// PASSO 18: Adicionar novo endereço ao catálogo
    /// 
    /// Quando um endereço é adicionado:
    /// • Valida todas as regras de negócio
    /// • Se marcado como principal, remove principal anterior do mesmo tipo
    /// • Adiciona à collection Enderecos
    /// • Atualiza timestamp de modificação
    /// 
    /// EXEMPLO:
    /// var endereco = new Endereco(
    ///     clienteId: cliente.Id,
    ///     tipo: TipoEndereco.Entrega,
    ///     cep: "01310100",
    ///     logradouro: "Avenida Paulista",
    ///     bairro: "Bela Vista",
    ///     cidade: "São Paulo",
    ///     estado: "SP",
    ///     numero: "100"
    /// );
    /// cliente.AdicionarEndereco(endereco);
    /// 
    /// REGRA: Um endereço principal por tipo
    /// Se passar ehPrincipal=true, todos os outros do mesmo tipo ficarão com ehPrincipal=false
    /// </summary>
    public void AdicionarEndereco(Endereco endereco)
    {
        if (endereco == null)
            throw new DomainException("Endereço não pode ser nulo.");

        // Validação: O endereço deve pertencer a este cliente
        if (endereco.ClienteId != Id)
            throw new DomainException("O endereço não pertence a este cliente.");

        // Se o novo endereço é principal, remover principal anterior do mesmo tipo
        if (endereco.EhPrincipal)
        {
            var enderecoPrincipalAnterior = Enderecos
                .FirstOrDefault(e => e.Tipo == endereco.Tipo && e.EhPrincipal && e.Ativo);

            if (enderecoPrincipalAnterior != null)
            {
                enderecoPrincipalAnterior.MarcarComoPrincipal(false);
            }
        }

        Enderecos.Add(endereco);
        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// PASSO 25: Soft Delete do Cliente
    /// 
    /// Marca o cliente como deletado sem remover do banco:
    /// • Cliente.Ativo = false
    /// • Todos os endereços.Ativo = false
    /// • Histórico de pedidos é mantido
    /// • Pode ser reativado se necessário
    /// 
    /// REGRA DE NEGÓCIO:
    /// • Um cliente deletado não pode fazer novos pedidos
    /// • Um cliente deletado não pode ser editado
    /// • Dados antigos são preservados para auditoria
    /// 
    /// EXEMPLO:
    /// cliente.DeletarLogicamente();
    /// // Agora cliente.Ativo = false
    /// // E cliente.Enderecos.All(e => !e.Ativo) = true
    /// </summary>
    public void DeletarLogicamente()
    {
        if (!Ativo)
            throw new DomainException("Este cliente já estava deletado.");

        // Marcar como inativo
        Ativo = false;

        // Deletar logicamente todos os endereços
        foreach (var endereco in Enderecos.Where(e => e.Ativo))
        {
            endereco.DeletarLogicamente();
        }

        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// PASSO 25: Reativar Cliente Deletado
    /// 
    /// Desfaz uma exclusão lógica anterior
    /// • Cliente.Ativo = true
    /// • Todos os endereços.Ativo = true
    /// 
    /// EXEMPLO:
    /// cliente.Reativar();
    /// // Agora cliente.Ativo = true
    /// // E todos os endereços são reativados
    /// </summary>
    public void Reativar()
    {
        if (Ativo)
            throw new DomainException("Este cliente já está ativo.");

        Ativo = true;

        // Reativar todos os endereços
        foreach (var endereco in Enderecos.Where(e => !e.Ativo))
        {
            endereco.Reativar();
        }

        DataAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// PASSO 24: Editar dados do cliente
    /// 
    /// Permite atualizar:
    /// • NomeCompleto
    /// 
    /// NÃO permite editar:
    /// • Cpf (imutável por Lei)
    /// • Email (IMUTÁVEL POR SEGURANÇA - vem do JWT Token no registro)
    /// • IdentityId (linked ao ASP.NET Identity)
    /// • Id (identificador único)
    /// 
    /// VALIDAÇÕES:
    /// • NomeCompleto não pode ser vazio
    /// • Cliente deve estar Ativo
    /// 
    /// EXEMPLO:
    /// cliente.Editar(
    ///     nomeCompleto: "João Pedro Silva"
    /// );
    /// // Email permanece inalterado
    /// </summary>
    public void Editar(string nomeCompleto)
    {
        if (!Ativo)
            throw new DomainException("Não é possível editar um cliente deletado.");

        if (string.IsNullOrWhiteSpace(nomeCompleto))
            throw new DomainException("Nome completo não pode ser vazio.");

        NomeCompleto = nomeCompleto.Trim();
        DataAtualizacao = DateTime.UtcNow;
        // Email permanece imutável - não é modificado
    }
}