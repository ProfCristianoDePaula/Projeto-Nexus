using Mapster;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Domain.Enums;
using NexusEcommerce.Usuario.Infrastructure.Data;

namespace NexusEcommerce.Usuario.Infrastructure.Services;

public class ClienteService(ApplicationDbContext context, IConsultaCepService cepService) : IClienteService
{
    /// <summary>
    /// Cria um novo cliente no banco de dados com dados completos de perfil.
    /// 
    /// Suporta DOIS fluxos de preenchimento de endereço:
    /// 
    /// FLUXO 1 - ViaCEP (automático):
    /// - Frontend valida CEP e recebe PrecisaDadosManual=false
    /// - CEP vem preenchido, Logradouro/Bairro/Localidade/Uf vêm do ViaCEP
    /// - Service NÃO precisa consultar novamente (dados já validados no controller)
    /// 
    /// FLUXO 2 - Manual (fallback):
    /// - Frontend valida CEP e recebe PrecisaDadosManual=true
    /// - CEP vem preenchido + Logradouro, Bairro, Localidade, Uf preenchidos manualmente
    /// - Service usa dados manuais conforme fornecidos
    /// 
    /// Segurança (Fast-Fail no Controller):
    /// - Se dados manuais necessários mas não preenchidos → 400 Bad Request no controller
    /// - ClienteService sempre recebe dados COMPLETOS e validados
    /// - Nunca temos CEP sem endereço completo aqui
    /// 
    /// Fluxo:
    /// 1. Cria entidade Cliente com dados básicos (identityId, nome, cpf, email)
    /// 2. Atribui endereço completo ao cliente (ViaCEP ou manual)
    /// 3. Persiste no DbSet Clientes
    /// 4. Retorna ClienteResponseDto via Mapster
    /// 
    /// Exceções:
    /// - DomainException: Se CEP ou dados de domínio forem inválidos
    /// - DbUpdateException: Se falhar ao salvar no banco (duplicatas, restrições, etc)
    /// </summary>
    public async Task<ClienteResponseDto> CriarClienteAsync(string identityId, string email, CompletarPerfilDto dto)
    {
        // Domínio executa as regras de negócio (Rich Entity Pattern)
        // Construtor garante que cliente é criado em estado válido
        var cliente = new Cliente(identityId, dto.NomeCompleto, dto.Cpf, email);

        // Método de domínio responsável por validar e aplicar endereço
        // IMPORTANTE: Aqui os dados são SEMPRE completos (validação fast-fail já ocorreu no controller)
        // Usa dados do CompletarPerfilDto que podem vir de:
        // - ViaCEP (se CEP completo)
        // - Preenchimento manual (se CEP incompleto/não encontrado)
        cliente.AtribuirEndereco(
            dto.Cep,
            dto.Logradouro ?? "",              // Sempre preenchido pelo fast-fail validation
            dto.Bairro ?? "",
            dto.Localidade ?? "",
            dto.Uf ?? "",
            dto.NumeroEndereco
        );

        // Registra a entidade no contexto do Entity Framework
        context.Clientes.Add(cliente);

        // Persiste todas as alterações ao banco de dados de forma assincronizada
        await context.SaveChangesAsync();

        // Mapster transforma a Entidade rica em um DTO de saída simples (projeção)
        // DTO contém apenas dados públicos seguros para retornar ao cliente
        return cliente.Adapt<ClienteResponseDto>();
    }

    /// <summary>
    /// Busca um cliente pelo seu IdentityId (identificador do ASP.NET Identity).
    /// 
    /// Fluxo:
    /// 1. Consulta o DbSet Clientes filtrando por IdentityId
    /// 2. Se encontrado: mapeia para ClienteResponseDto usando Mapster
    /// 3. Se não encontrado: retorna null (busca legítima que não achou resultado)
    /// 
    /// Observação: FirstOrDefaultAsync retorna null se nenhum cliente encontrado
    /// (não lança exceção, permitindo tratamento elegante de "não encontrado")
    /// </summary>
    public async Task<ClienteResponseDto?> ObterPorIdentityIdAsync(string identityId)
    {
        // Busca assincronamente o primeiro (único) cliente com esse IdentityId
        // IdentityId é chave de negócio que vincula ao usuário do Identity
        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.IdentityId == identityId);

        // Se cliente não existe, retorna null (observable difference from error)
        if (cliente == null)
            return null;

        // Mapster transforma entidade Cliente em DTO ClienteResponseDto
        // Projeção de domínio para camada de aplicação (padrão anti-corruption layer)
        return cliente.Adapt<ClienteResponseDto>();
    }

    /// <summary>
    /// Busca um cliente pelo seu email.
    /// 
    /// Fluxo:
    /// 1. Consulta o DbSet Clientes filtrando por Email (case-insensitive)
    /// 2. Se encontrado: mapeia para ClienteResponseDto usando Mapster
    /// 3. Se não encontrado: retorna null
    /// 
    /// Observação: Email é case-insensitive em HTTP/SMTP standards
    /// EF Core normaliza strings por padrão em SQL Server
    /// 
    /// Performance: Email pode ser indexado no banco para melhorar queries
    /// </summary>
    public async Task<ClienteResponseDto?> ObterPorEmailAsync(string email)
    {
        // Busca assincronamente o primeiro (único) cliente com esse email
        // Email é identificador único de usuário (login identifier)
        // EF Core normaliza email em minúsculas automaticamente em SQL Server
        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Email == email);

        // Se cliente não existe, retorna null (observable difference from error)
        if (cliente == null)
            return null;

        // Mapster transforma entidade Cliente em DTO ClienteResponseDto
        // Projeção de domínio para camada de aplicação (padrão anti-corruption layer)
        return cliente.Adapt<ClienteResponseDto>();
    }

    /// <summary>
    /// PASSO 21: Obter cliente por ID
    /// </summary>
    public async Task<ClienteResponseDto?> ObterPorIdAsync(Guid clienteId)
    {
        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente == null)
            return null;

        return cliente.Adapt<ClienteResponseDto>();
    }

    /// <summary>
    /// PASSO 23: Listar clientes com paginação
    /// </summary>
    public async Task<PaginatedResponse<ClienteListaDto>> ListarComPaginacaoAsync(int pageNumber, int pageSize)
    {
        // Validações
        if (pageNumber < 1)
            throw new ArgumentException("Página deve ser maior que 0", nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentException("Tamanho da página deve estar entre 1 e 100", nameof(pageSize));

        // Contar total de clientes (sem paginação)
        var totalCount = await context.Clientes.CountAsync();

        // Calcular skip (quantos registros pular)
        var skip = (pageNumber - 1) * pageSize;

        // Buscar registros da página atual
        var clientes = await context.Clientes
            .OrderByDescending(c => c.DataCriacao)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync();

        // Mapear para DTOs
        var items = clientes.Adapt<List<ClienteListaDto>>();

        // Calcular total de páginas
        var totalPages = (totalCount + pageSize - 1) / pageSize;

        return new PaginatedResponse<ClienteListaDto>(
            Items: items,
            TotalCount: totalCount,
            PageNumber: pageNumber,
            PageSize: pageSize,
            TotalPages: totalPages
        );
    }

    /// <summary>
    /// PASSO 24: Editar cliente
    /// 
    /// Atualiza apenas o nome do cliente.
    /// Email é IMUTÁVEL após criação (vem do JWT Token no registro).
    /// </summary>
    public async Task<ClienteResponseDto> EditarAsync(Guid clienteId, string nomeCompleto)
    {
        // Buscar cliente
        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente == null)
            throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

        // Chamar método de domínio que encapsula validações
        // Email não é passado - é imutável
        cliente.Editar(nomeCompleto);

        // Persistir mudanças
        await context.SaveChangesAsync();

        return cliente.Adapt<ClienteResponseDto>();
    }

    /// <summary>
    /// PASSO 25: Soft delete de cliente
    /// </summary>
    public async Task DeletarClienteAsync(Guid clienteId)
    {
        // Buscar cliente
        var cliente = await context.Clientes
            .Include(c => c.Enderecos)
            .FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente == null)
            throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

        // Chamar método de domínio que também deleta endereços
        cliente.DeletarLogicamente();

        // Persistir mudanças
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// PASSO 26: Buscar clientes por termo (Nome, Email, Endereço)
    /// 
    /// Busca por:
    /// - Nome completo
    /// - Email
    /// - Logradouro, Bairro, Cidade, UF (endereço)
    /// 
    /// Para buscar por CPF, use BuscarPorCpfAsync
    /// </summary>
    public async Task<PaginatedResponse<ClienteListaDto>> BuscarAsync(string termo, int pageNumber, int pageSize)
    {
        // Validações
        if (string.IsNullOrWhiteSpace(termo))
            throw new ArgumentException("Termo de busca não pode ser vazio", nameof(termo));

        if (pageNumber < 1)
            throw new ArgumentException("Página deve ser maior que 0", nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentException("Tamanho da página deve estar entre 1 e 100", nameof(pageSize));

        // Normalizar termo (minúsculas)
        var termoNormalizado = termo.ToLower().Trim();

        // QUERY 1: Buscar ClienteIds por dados do cliente (Nome, Email)
        // Sem CPF (usa endpoint separado)
        var clienteIdsPorCliente = await context.Clientes
            .Where(c => c.Ativo)  // Apenas ativos (soft delete)
            .Where(c =>
                c.NomeCompleto.ToLower().Contains(termoNormalizado) ||
                c.Email.ToLower().Contains(termoNormalizado)
            )
            .Select(c => c.Id)
            .ToListAsync();

        // QUERY 2: Buscar ClienteIds por dados de endereço
        var clienteIdsPorEndereco = await context.Enderecos
            .Where(e => e.Ativo)  // Apenas endereços ativos (soft delete)
            .Where(e =>
                e.Logradouro.ToLower().Contains(termoNormalizado) ||
                e.Bairro.ToLower().Contains(termoNormalizado) ||
                e.Cidade.ToLower().Contains(termoNormalizado) ||
                e.Estado.ToLower().Contains(termoNormalizado)
            )
            .Select(e => e.ClienteId)
            .Distinct()
            .ToListAsync();

        // COMBINAR: Union dos dois sets de IDs
        var clienteIdsCombinados = clienteIdsPorCliente
            .Union(clienteIdsPorEndereco)
            .ToList();

        // Se nenhum resultado, retornar lista vazia
        if (!clienteIdsCombinados.Any())
        {
            return new PaginatedResponse<ClienteListaDto>(
                Items: new List<ClienteListaDto>(),
                TotalCount: 0,
                PageNumber: pageNumber,
                PageSize: pageSize,
                TotalPages: 0
            );
        }

        // QUERY 3: Buscar clientes completos com paginação
        var totalCount = clienteIdsCombinados.Count;
        var skip = (pageNumber - 1) * pageSize;

        var clientes = await context.Clientes
            .Where(c => clienteIdsCombinados.Contains(c.Id))
            .OrderByDescending(c => c.DataCriacao)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync();

        // Mapear para DTOs
        var items = clientes.Adapt<List<ClienteListaDto>>();

        // Calcular total de páginas
        var totalPages = (totalCount + pageSize - 1) / pageSize;

        return new PaginatedResponse<ClienteListaDto>(
            Items: items,
            TotalCount: totalCount,
            PageNumber: pageNumber,
            PageSize: pageSize,
            TotalPages: totalPages
        );
    }

    /// <summary>
    /// PASSO 26B: Buscar cliente por CPF
    /// 
    /// Endpoint separado porque CPF é um Value Object que precisa ser processado em memória
    /// </summary>
    public async Task<PaginatedResponse<ClienteListaDto>> BuscarPorCpfAsync(string cpf, int pageNumber, int pageSize)
    {
        // Validações
        if (string.IsNullOrWhiteSpace(cpf))
            throw new ArgumentException("CPF não pode ser vazio", nameof(cpf));

        if (pageNumber < 1)
            throw new ArgumentException("Página deve ser maior que 0", nameof(pageNumber));

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentException("Tamanho da página deve estar entre 1 e 100", nameof(pageSize));

        // Normalizar CPF (remove formatação)
        var cpfNormalizado = cpf.Replace(".", "").Replace("-", "").Trim();

        // Buscar clientes com o CPF (traz para memória para processar Value Object)
        var clientesComCpf = await context.Clientes
            .Where(c => c.Ativo)  // Apenas ativos (soft delete)
            .ToListAsync();  // ← Traz para memória primeiro

        // Filtrar em memória por CPF (Value Object)
        var clientesComCpfFiltrado = clientesComCpf
            .Where(c => c.Cpf.Numero == cpfNormalizado)
            .OrderByDescending(c => c.DataCriacao)
            .ToList();

        // Se nenhum resultado
        if (!clientesComCpfFiltrado.Any())
        {
            return new PaginatedResponse<ClienteListaDto>(
                Items: new List<ClienteListaDto>(),
                TotalCount: 0,
                PageNumber: pageNumber,
                PageSize: pageSize,
                TotalPages: 0
            );
        }

        // Extrair IDs e aplicar paginação
        var clienteIds = clientesComCpfFiltrado
            .Select(c => c.Id)
            .ToList();

        var totalCount = clienteIds.Count;
        var skip = (pageNumber - 1) * pageSize;
        var paginatedIds = clienteIds
            .Skip(skip)
            .Take(pageSize)
            .ToList();

        // Buscar clientes completos
        var clientes = await context.Clientes
            .Where(c => paginatedIds.Contains(c.Id))
            .OrderByDescending(c => c.DataCriacao)
            .ToListAsync();

        // Mapear para DTOs
        var items = clientes.Adapt<List<ClienteListaDto>>();

        // Calcular total de páginas
        var totalPages = (totalCount + pageSize - 1) / pageSize;

        return new PaginatedResponse<ClienteListaDto>(
            Items: items,
            TotalCount: totalCount,
            PageNumber: pageNumber,
            PageSize: pageSize,
            TotalPages: totalPages
        );
    }

    /// <summary>
    /// PASSO 29: Adicionar novo endereço ao catálogo do cliente
    /// 
    /// Reutiliza mesma lógica de busca de CEP do cadastro de cliente:
    /// 1. Busca CEP automaticamente via ViaCEP
    /// 2. Se encontrado: completa os dados
    /// 3. Se não encontrado: libera preenchimento manual
    /// </summary>
    public async Task<EnderecoResponseDto> AdicionarEnderecoAsync(Guid clienteId, CriarEnderecoRequestDto request)
    {
        // Validações básicas
        if (clienteId == Guid.Empty)
            throw new ArgumentException("ClienteId não pode ser vazio", nameof(clienteId));

        if (request == null)
            throw new ArgumentException("Request não pode ser nulo", nameof(request));

        if (string.IsNullOrWhiteSpace(request.Cep))
            throw new ArgumentException("CEP é obrigatório", nameof(request));

        // Buscar cliente
        var cliente = await context.Clientes
            .Include(c => c.Enderecos)
            .FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente == null)
            throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

        // Normalizar CEP
        var cepLimpo = request.Cep.Replace("-", "").Replace(".", "").Trim();

        // Validar formato CEP
        if (cepLimpo.Length != 8 || !cepLimpo.All(char.IsDigit))
            throw new ArgumentException("CEP inválido. Deve conter 8 dígitos", nameof(request));

        // Tentar buscar no ViaCEP
        string logradouro = request.Logradouro ?? "";
        string bairro = request.Bairro ?? "";
        string cidade = request.Cidade ?? "";
        string estado = request.Estado ?? "";

        var enderecoCep = await cepService.BuscarEnderecoPorCepAsync(cepLimpo);

        if (enderecoCep != null)
        {
            // ViaCEP retornou dados
            logradouro = enderecoCep.Logradouro;
            bairro = enderecoCep.Bairro;
            cidade = enderecoCep.Localidade;
            estado = enderecoCep.Uf;
        }
        else if (string.IsNullOrWhiteSpace(logradouro) || 
                 string.IsNullOrWhiteSpace(bairro) || 
                 string.IsNullOrWhiteSpace(cidade) || 
                 string.IsNullOrWhiteSpace(estado))
        {
            // ViaCEP não achou e dados manuais incompletos
            throw new ArgumentException(
                "CEP não encontrado no ViaCEP. Preencha os dados manuais: Logradouro, Bairro, Cidade e Estado.",
                nameof(request));
        }

        // Criar novo endereço
        var endereco = new Endereco(
            clienteId: clienteId,
            tipo: (TipoEndereco)request.Tipo,
            cep: cepLimpo,
            logradouro: logradouro,
            bairro: bairro,
            cidade: cidade,
            estado: estado,
            numero: request.Numero,
            complemento: request.Complemento,
            ehPrincipal: request.EhPrincipal
        );

        // Adicionar ao catálogo do cliente
        cliente.AdicionarEndereco(endereco);

        // Salvar
        await context.SaveChangesAsync();

        // Retornar DTO
        return endereco.Adapt<EnderecoResponseDto>();
    }

    /// <summary>
    /// PASSO 29B: Listar endereços do cliente
    /// </summary>
    public async Task<List<EnderecoResponseDto>> ListarEnderecosAsync(Guid clienteId, int? tipo = null)
    {
        // Validações
        if (clienteId == Guid.Empty)
            throw new ArgumentException("ClienteId não pode ser vazio", nameof(clienteId));

        // Buscar cliente com endereços
        var cliente = await context.Clientes
            .Include(c => c.Enderecos)
            .FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente == null)
            throw new ArgumentException($"Cliente com ID {clienteId} não encontrado", nameof(clienteId));

        // Filtrar endereços ativos
        var enderecos = cliente.Enderecos
            .Where(e => e.Ativo)
            .ToList();

        // Filtrar por tipo se especificado
        if (tipo.HasValue)
            enderecos = enderecos.Where(e => (int)e.Tipo == tipo.Value).ToList();

        // Mapear para DTOs
        return enderecos.Adapt<List<EnderecoResponseDto>>();
    }

    /// <summary>
    /// PASSO 29C: Obter endereço principal do cliente
    /// </summary>
    public async Task<EnderecoResponseDto?> ObterEnderecoPrincipalAsync(Guid clienteId)
    {
        if (clienteId == Guid.Empty)
            throw new ArgumentException("ClienteId não pode ser vazio", nameof(clienteId));

        var endereco = await context.Enderecos
            .Where(e => e.ClienteId == clienteId && e.Ativo && e.EhPrincipal)
            .FirstOrDefaultAsync();

        if (endereco == null)
            return null;

        return endereco.Adapt<EnderecoResponseDto>();
    }

    /// <summary>
    /// PASSO 29D: Atualizar endereço existente
    /// </summary>
    public async Task<EnderecoResponseDto> AtualizarEnderecoAsync(Guid enderecoId, EditarEnderecoRequestDto request)
    {
        if (enderecoId == Guid.Empty)
            throw new ArgumentException("EnderecoId não pode ser vazio", nameof(enderecoId));

        if (request == null)
            throw new ArgumentException("Request não pode ser nulo", nameof(request));

        var endereco = await context.Enderecos.FirstOrDefaultAsync(e => e.Id == enderecoId);

        if (endereco == null)
            throw new ArgumentException($"Endereço com ID {enderecoId} não encontrado", nameof(enderecoId));

        // Normalizar CEP
        var cepLimpo = request.Cep.Replace("-", "").Replace(".", "").Trim();

        // Validar formato CEP
        if (cepLimpo.Length != 8 || !cepLimpo.All(char.IsDigit))
            throw new ArgumentException("CEP inválido. Deve conter 8 dígitos", nameof(request));

        // Tentar buscar no ViaCEP
        string logradouro = request.Logradouro ?? "";
        string bairro = request.Bairro ?? "";
        string cidade = request.Cidade ?? "";
        string estado = request.Estado ?? "";

        var enderecoCep = await cepService.BuscarEnderecoPorCepAsync(cepLimpo);

        if (enderecoCep != null)
        {
            logradouro = enderecoCep.Logradouro;
            bairro = enderecoCep.Bairro;
            cidade = enderecoCep.Localidade;
            estado = enderecoCep.Uf;
        }
        else if (string.IsNullOrWhiteSpace(logradouro) || 
                 string.IsNullOrWhiteSpace(bairro) || 
                 string.IsNullOrWhiteSpace(cidade) || 
                 string.IsNullOrWhiteSpace(estado))
        {
            throw new ArgumentException(
                "CEP não encontrado no ViaCEP. Preencha os dados manuais.",
                nameof(request));
        }

        // Editar endereço
        endereco.Editar(
            tipo: (TipoEndereco)request.Tipo,
            cep: cepLimpo,
            logradouro: logradouro,
            bairro: bairro,
            cidade: cidade,
            estado: estado,
            numero: request.Numero,
            complemento: request.Complemento,
            ehPrincipal: request.EhPrincipal
        );

        await context.SaveChangesAsync();

        return endereco.Adapt<EnderecoResponseDto>();
    }

    /// <summary>
    /// PASSO 29E: Deletar endereço (soft delete)
    /// </summary>
    public async Task DeletarEnderecoAsync(Guid enderecoId)
    {
        if (enderecoId == Guid.Empty)
            throw new ArgumentException("EnderecoId não pode ser vazio", nameof(enderecoId));

        var endereco = await context.Enderecos.FirstOrDefaultAsync(e => e.Id == enderecoId);

        if (endereco == null)
            throw new ArgumentException($"Endereço com ID {enderecoId} não encontrado", nameof(enderecoId));

        endereco.DeletarLogicamente();

        await context.SaveChangesAsync();
    }
}