// ============================================================================
// CLASSE: EnderecoesController
// RESPONSABILIDADE: Controlador REST que expõe endpoints para CRUD de Endereços
// ARQUITETURA: API Layer (Presentation) - Comunica com Infrastructure Layer
// PADRÃO: RESTful API com status HTTP apropriados e tratamento de erros
// PASSO: 27 - Todos os endpoints de CRUD de Endereços
// ============================================================================
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace NexusEcommerce.Usuario.API.Controllers
{
    // ========================================================================
    // ROTA DA API: /api/clientes/{clienteId}/enderecos
    // DESCRIÇÃO: Todos os endpoints de endereços estão relacionados a um cliente
    // ESTRUTURA: RESTful aninhada - /clientes/{id}/enderecos
    // ========================================================================
    [ApiController]
    [Route("api/clientes/{clienteId}/enderecos")]
    [Authorize] // Requer autenticação para acessar qualquer endpoint desta controller
    public class EnderecosController : ControllerBase
    {
        // ====================================================================
        // PROPRIEDADE: _context
        // TIPO: ApplicationDbContext
        // RESPONSABILIDADE: Context do Entity Framework para acesso ao banco de dados
        //                   Fornece DbSet<Cliente>, DbSet<Endereco>, SaveChangesAsync()
        // INJEÇÃO: Via construtor (Dependency Injection)
        // ====================================================================
        private readonly ApplicationDbContext _context;

        // ====================================================================
        // PROPRIEDADE: _viaCepService
        // TIPO: IConsultaCepService
        // RESPONSABILIDADE: Interface para consultar CEP via ViaCEP API
        //                   Completa endereços automaticamente ou permite manual
        // INJEÇÃO: Via construtor (Dependency Injection)
        // ====================================================================
        private readonly IConsultaCepService _viaCepService;

        // ====================================================================
        // CONSTRUTOR: EnderecoesController
        // RESPONSABILIDADE: Inicializar o controlador com as dependências
        //                   necessárias (Injeção de Dependência)
        // PARÂMETRO context: Instância do ApplicationDbContext do EF Core
        // PARÂMETRO viaCepService: Instância de IConsultaCepService para CEP
        // ====================================================================
        public EnderecosController(ApplicationDbContext context, IConsultaCepService viaCepService)
        {
            // Atribui o context injetado à propriedade privada da classe
            _context = context;
            // Atribui o serviço de CEP injetado à propriedade privada da classe
            _viaCepService = viaCepService;
        }

        // ====================================================================
        // PASSO 27.1: POST
        // ENDPOINT: POST /api/clientes/{clienteId}/enderecos
        // RESPONSABILIDADE: Criar um novo endereço para um cliente
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 201 Created com dados do endereço criado
        // CORPO: CriarEnderecoRequestDto com informações do novo endereço
        // PASSO 29+: Adiciona lógica inteligente de CEP (ViaCEP + fallback manual)
        // ====================================================================
        [HttpPost]
        [ProducesResponseType(typeof(EnderecoResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CriarEndereco(
            // ID do cliente proprietário do endereço (vem da URL)
            [FromRoute] Guid clienteId,
            // Dados do novo endereço (vem do corpo da requisição em formato JSON)
            [FromBody] CriarEnderecoRequestDto request)
        {
            try
            {
                // Valida se o clienteId é válido (não é Guid vazio)
                if (clienteId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do cliente é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CLIENT_ID_FORMAT"
                    });
                }

                // Valida se o objeto request é nulo
                if (request == null)
                {
                    // Retorna 400 Bad Request indicando que o corpo é obrigatório
                    return BadRequest(new 
                    { 
                        // Mensagem indicando que o corpo da requisição é necessário
                        mensagem = "Corpo da requisição é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "REQUEST_BODY_REQUIRED"
                    });
                }

                // Validação: CEP é obrigatório
                if (string.IsNullOrWhiteSpace(request.Cep))
                {
                    return BadRequest(new
                    {
                        mensagem = "CEP é obrigatório.",
                        erro = "CEP_REQUIRED"
                    });
                }

                // Validação: Número é obrigatório
                if (string.IsNullOrWhiteSpace(request.Numero))
                {
                    return BadRequest(new
                    {
                        mensagem = "Número do imóvel é obrigatório.",
                        erro = "NUMERO_REQUIRED"
                    });
                }

                // PASSO 29+: Lógica inteligente de CEP
                // 1. Normaliza o CEP (remove caracteres especiais)
                var cepLimpo = request.Cep.Replace("-", "").Replace(".", "").Trim();

                // 2. Valida formato do CEP (deve ter 8 dígitos)
                if (cepLimpo.Length != 8 || !cepLimpo.All(char.IsDigit))
                {
                    return BadRequest(new
                    {
                        mensagem = "CEP inválido. Deve conter 8 dígitos.",
                        erro = "INVALID_CEP_FORMAT"
                    });
                }

                // 3. Tenta buscar endereço no ViaCEP
                string logradouro = request.Logradouro ?? "";
                string bairro = request.Bairro ?? "";
                string cidade = request.Cidade ?? "";
                string estado = request.Estado ?? "";

                var enderecoCep = await _viaCepService.BuscarEnderecoPorCepAsync(cepLimpo);

                // 4. Se CEP encontrado no ViaCEP, usa os dados retornados
                if (enderecoCep != null)
                {
                    logradouro = enderecoCep.Logradouro;
                    bairro = enderecoCep.Bairro;
                    cidade = enderecoCep.Localidade;
                    estado = enderecoCep.Uf;
                }
                // 5. Se CEP não encontrado, exige preenchimento manual dos dados
                else if (string.IsNullOrWhiteSpace(logradouro) || 
                         string.IsNullOrWhiteSpace(bairro) || 
                         string.IsNullOrWhiteSpace(cidade) || 
                         string.IsNullOrWhiteSpace(estado))
                {
                    return BadRequest(new
                    {
                        mensagem = "CEP não encontrado no ViaCEP. Preencha os dados manuais: Logradouro, Bairro, Cidade e Estado.",
                        erro = "CEP_NOT_FOUND_MANUAL_REQUIRED",
                        cep = request.Cep
                    });
                }

                // Busca o cliente no banco de dados usando o clienteId
                // Include(c => c.Enderecos) carrega a coleção de endereços relacionados
                var cliente = await _context.Clientes
                    .Include(c => c.Enderecos)
                    .FirstOrDefaultAsync(c => c.Id == clienteId && c.Ativo);

                // Verifica se o cliente foi encontrado e está ativo
                if (cliente == null)
                {
                    // Retorna 404 Not Found indicando que o cliente não existe ou está inativo
                    return NotFound(new 
                    { 
                        // Mensagem informando que o cliente não foi encontrado
                        mensagem = $"Cliente com ID {clienteId} não encontrado ou está inativo.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND_OR_INACTIVE",
                        // ID solicitado para referência
                        clienteId = clienteId
                    });
                }

                // Cria uma nova instância de Endereco com os dados da requisição
                // O construtor do Endereco valida automaticamente os dados
                var endereco = new Endereco(
                    // ID do cliente proprietário do endereço
                    clienteId: clienteId,
                    // Tipo de endereço (Residencial, Comercial, etc.)
                    tipo: (Domain.Enums.TipoEndereco)request.Tipo,
                    // CEP do endereço (já validado e normalizado acima)
                    cep: cepLimpo,
                    // Logradouro (preenchido via ViaCEP ou manual)
                    logradouro: logradouro,
                    // Bairro (preenchido via ViaCEP ou manual)
                    bairro: bairro,
                    // Cidade (preenchido via ViaCEP ou manual)
                    cidade: cidade,
                    // Estado (preenchido via ViaCEP ou manual)
                    estado: estado,
                    // Número da casa ou prédio
                    numero: request.Numero,
                    // Complemento opcional (apto, sala, etc.)
                    complemento: request.Complemento,
                    // Se deve ser marcado como endereço principal
                    ehPrincipal: request.EhPrincipal
                );

                // Valida e adiciona o endereço ao cliente usando o método de domínio
                // Este método encapsula a lógica de negócio de adicionar endereço
                cliente.AdicionarEndereco(endereco);

                // Adiciona explicitamente o endereço ao contexto para garantir rastreamento
                // Isso resolve problemas de concorrência otimista ao adicionar à coleção
                _context.Enderecos.Add(endereco);

                // Salva as mudanças no banco de dados
                // Tanto o Cliente quanto o Endereco serão salvos (relacionamento)
                await _context.SaveChangesAsync();

                // Mapeia o Endereco para EnderecoResponseDto usando Mapster
                // Converte a entidade de domínio para DTO de resposta
                var responseDto = endereco.Adapt<EnderecoResponseDto>();

                // Retorna 201 Created com:
                // - StatusCode 201 indicando novo recurso criado
                // - Header Location com a URL do novo recurso (GET /{enderecoId})
                // - Body contendo o EnderecoResponseDto
                return CreatedAtAction(
                    // Nome da ação para a URL (referencia a ação ObterEndereco)
                    nameof(ObterEndereco),
                    // Valores para construir a rota (clienteId e enderecoId)
                    new { clienteId = cliente.Id, enderecoId = endereco.Id },
                    // Body da resposta (dados do endereço criado)
                    responseDto);
            }
            catch (ArgumentException ex)
            {
                // Captura exceções de validação lançadas pelo construtor do Endereco
                return BadRequest(new 
                { 
                    // Mensagem de erro da validação
                    mensagem = ex.Message,
                    // Tipo de erro para identificação programática
                    erro = "VALIDATION_ERROR"
                });
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new 
                { 
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao criar endereço.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 27.2: GET /{enderecoId}
        // ENDPOINT: GET /api/clientes/{clienteId}/enderecos/{enderecoId}
        // RESPONSABILIDADE: Obter um endereço específico de um cliente
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com dados do endereço ou 404 Not Found
        // ====================================================================
        [HttpGet("{enderecoId}")]
        [ProducesResponseType(typeof(EnderecoResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObterEndereco(
            // ID do cliente proprietário (vem da URL)
            [FromRoute] Guid clienteId,
            // ID do endereço específico (vem da URL)
            [FromRoute] Guid enderecoId)
        {
            try
            {
                // Valida se o clienteId é válido (não é Guid vazio)
                if (clienteId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do cliente é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CLIENT_ID_FORMAT"
                    });
                }

                // Valida se o enderecoId é válido (não é Guid vazio)
                if (enderecoId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do endereço é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do endereço inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_ENDERECO_ID_FORMAT"
                    });
                }

                // Busca o endereço no banco de dados com as seguintes condições:
                // 1. ID deve corresponder a enderecoId
                // 2. ClienteId deve corresponder a clienteId (garante propriedade)
                // 3. Endereco.Ativo deve ser true (filtro soft delete)
                var endereco = await _context.Enderecos
                    .Where(e => 
                        e.Id == enderecoId && 
                        e.ClienteId == clienteId && 
                        e.Ativo)
                    .FirstOrDefaultAsync();

                // Verifica se o endereço foi encontrado
                if (endereco == null)
                {
                    // Retorna 404 Not Found indicando que o endereço não existe
                    return NotFound(new 
                    { 
                        // Mensagem informando que o endereço não foi encontrado
                        mensagem = $"Endereço com ID {enderecoId} não encontrado para o cliente {clienteId}.",
                        // Tipo de erro para identificação programática
                        erro = "ENDERECO_NOT_FOUND",
                        // IDs solicitados para referência
                        clienteId = clienteId,
                        enderecoId = enderecoId
                    });
                }

                // Mapeia o Endereco para EnderecoResponseDto usando Mapster
                // Converte a entidade de domínio para DTO de resposta
                var responseDto = endereco.Adapt<EnderecoResponseDto>();

                // Retorna 200 OK com os dados completos do endereço
                return Ok(responseDto);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new 
                { 
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao obter endereço.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 27.3: GET (sem ID)
        // ENDPOINT: GET /api/clientes/{clienteId}/enderecos
        // RESPONSABILIDADE: Listar todos os endereços de um cliente
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com lista de endereços do cliente
        // ====================================================================
        [HttpGet]
        [ProducesResponseType(typeof(List<EnderecoListaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ListarEnderecos([FromRoute] Guid clienteId)
        {
            try
            {
                // Valida se o clienteId é válido (não é Guid vazio)
                if (clienteId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do cliente é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CLIENT_ID_FORMAT"
                    });
                }

                // Primeiro, verifica se o cliente existe e está ativo
                var clienteExiste = await _context.Clientes
                    .Where(c => c.Id == clienteId && c.Ativo)
                    .AnyAsync();

                // Se o cliente não existe, retorna 404
                if (!clienteExiste)
                {
                    // Retorna 404 Not Found indicando que o cliente não existe
                    return NotFound(new 
                    { 
                        // Mensagem informando que o cliente não foi encontrado
                        mensagem = $"Cliente com ID {clienteId} não encontrado ou está inativo.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND_OR_INACTIVE",
                        // ID solicitado para referência
                        clienteId = clienteId
                    });
                }

                // Busca todos os endereços do cliente que estão ativos
                // OrderByDescending(e => e.EhPrincipal) coloca o endereço principal primeiro
                // ThenByDescending(e => e.DataCriacao) ordena os demais por data de criação
                var enderecos = await _context.Enderecos
                    .Where(e => e.ClienteId == clienteId && e.Ativo)
                    .OrderByDescending(e => e.EhPrincipal)
                    .ThenByDescending(e => e.DataCriacao)
                    .ToListAsync();

                // Mapeia a lista de Endereco para lista de EnderecoListaDto usando Mapster
                // Converte entidades de domínio para DTOs de resposta
                var responseDtos = enderecos.Adapt<List<EnderecoListaDto>>();

                // Retorna 200 OK com a lista de endereços
                return Ok(responseDtos);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new 
                { 
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao listar endereços.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 27.4: PUT /{enderecoId}
        // ENDPOINT: PUT /api/clientes/{clienteId}/enderecos/{enderecoId}
        // RESPONSABILIDADE: Editar um endereço existente de um cliente
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com dados atualizados ou 404/400
        // CORPO: EditarEnderecoRequestDto com novos dados do endereço
        // PASSO 29+: Adiciona lógica inteligente de CEP (ViaCEP + fallback manual)
        // ====================================================================
        [HttpPut("{enderecoId}")]
        [ProducesResponseType(typeof(EnderecoResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> EditarEndereco(
            // ID do cliente proprietário (vem da URL)
            [FromRoute] Guid clienteId,
            // ID do endereço a editar (vem da URL)
            [FromRoute] Guid enderecoId,
            // Novos dados do endereço (vem do corpo da requisição em formato JSON)
            [FromBody] EditarEnderecoRequestDto request)
        {
            try
            {
                // Valida se o clienteId é válido (não é Guid vazio)
                if (clienteId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do cliente é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CLIENT_ID_FORMAT"
                    });
                }

                // Valida se o enderecoId é válido (não é Guid vazio)
                if (enderecoId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do endereço é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do endereço inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_ENDERECO_ID_FORMAT"
                    });
                }

                // Valida se o objeto request é nulo
                if (request == null)
                {
                    // Retorna 400 Bad Request indicando que o corpo é obrigatório
                    return BadRequest(new 
                    { 
                        // Mensagem indicando que o corpo da requisição é necessário
                        mensagem = "Corpo da requisição é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "REQUEST_BODY_REQUIRED"
                    });
                }

                // Validação: CEP é obrigatório
                if (string.IsNullOrWhiteSpace(request.Cep))
                {
                    return BadRequest(new
                    {
                        mensagem = "CEP é obrigatório.",
                        erro = "CEP_REQUIRED"
                    });
                }

                // Validação: Número é obrigatório
                if (string.IsNullOrWhiteSpace(request.Numero))
                {
                    return BadRequest(new
                    {
                        mensagem = "Número do imóvel é obrigatório.",
                        erro = "NUMERO_REQUIRED"
                    });
                }

                // PASSO 29+: Lógica inteligente de CEP
                // 1. Normaliza o CEP (remove caracteres especiais)
                var cepLimpo = request.Cep.Replace("-", "").Replace(".", "").Trim();

                // 2. Valida formato do CEP (deve ter 8 dígitos)
                if (cepLimpo.Length != 8 || !cepLimpo.All(char.IsDigit))
                {
                    return BadRequest(new
                    {
                        mensagem = "CEP inválido. Deve conter 8 dígitos.",
                        erro = "INVALID_CEP_FORMAT"
                    });
                }

                // 3. Tenta buscar endereço no ViaCEP
                string logradouro = request.Logradouro ?? "";
                string bairro = request.Bairro ?? "";
                string cidade = request.Cidade ?? "";
                string estado = request.Estado ?? "";

                var enderecoCep = await _viaCepService.BuscarEnderecoPorCepAsync(cepLimpo);

                // 4. Se CEP encontrado no ViaCEP, usa os dados retornados
                if (enderecoCep != null)
                {
                    logradouro = enderecoCep.Logradouro;
                    bairro = enderecoCep.Bairro;
                    cidade = enderecoCep.Localidade;
                    estado = enderecoCep.Uf;
                }
                // 5. Se CEP não encontrado, exige preenchimento manual dos dados
                else if (string.IsNullOrWhiteSpace(logradouro) || 
                         string.IsNullOrWhiteSpace(bairro) || 
                         string.IsNullOrWhiteSpace(cidade) || 
                         string.IsNullOrWhiteSpace(estado))
                {
                    return BadRequest(new
                    {
                        mensagem = "CEP não encontrado no ViaCEP. Preencha os dados manuais: Logradouro, Bairro, Cidade e Estado.",
                        erro = "CEP_NOT_FOUND_MANUAL_REQUIRED",
                        cep = request.Cep
                    });
                }

                // Busca o endereço no banco de dados com validações de propriedade
                var endereco = await _context.Enderecos
                    .Where(e => 
                        e.Id == enderecoId && 
                        e.ClienteId == clienteId && 
                        e.Ativo)
                    .FirstOrDefaultAsync();

                // Verifica se o endereço foi encontrado
                if (endereco == null)
                {
                    // Retorna 404 Not Found indicando que o endereço não existe
                    return NotFound(new 
                    { 
                        // Mensagem informando que o endereço não foi encontrado
                        mensagem = $"Endereço com ID {enderecoId} não encontrado para o cliente {clienteId}.",
                        // Tipo de erro para identificação programática
                        erro = "ENDERECO_NOT_FOUND",
                        // IDs solicitados para referência
                        clienteId = clienteId,
                        enderecoId = enderecoId
                    });
                }

                // Chama o método de domínio Editar() para atualizar os dados do endereço
                // Este método valida os dados automaticamente no construtor
                endereco.Editar(
                    // Novo tipo de endereço
                    tipo: (Domain.Enums.TipoEndereco)request.Tipo,
                    // Novo CEP (já validado e normalizado acima)
                    cep: cepLimpo,
                    // Novo logradouro (preenchido via ViaCEP ou manual)
                    logradouro: logradouro,
                    // Novo bairro (preenchido via ViaCEP ou manual)
                    bairro: bairro,
                    // Nova cidade (preenchido via ViaCEP ou manual)
                    cidade: cidade,
                    // Novo estado (preenchido via ViaCEP ou manual)
                    estado: estado,
                    // Novo número
                    numero: request.Numero,
                    // Novo complemento
                    complemento: request.Complemento
                );

                // Se o endereço deve ser marcado como principal, executa a marcação
                if (request.EhPrincipal)
                {
                    // Marca este endereço como principal (método de domínio)
                    endereco.MarcarComoPrincipal(request.EhPrincipal);
                }

                // Salva as mudanças no banco de dados
                await _context.SaveChangesAsync();

                // Mapeia o Endereco atualizado para EnderecoResponseDto usando Mapster
                // Converte a entidade de domínio para DTO de resposta
                var responseDto = endereco.Adapt<EnderecoResponseDto>();

                // Retorna 200 OK com os dados atualizados do endereço
                return Ok(responseDto);
            }
            catch (ArgumentException ex)
            {
                // Captura exceções de validação lançadas pelos métodos de domínio
                return BadRequest(new 
                { 
                    // Mensagem de erro da validação
                    mensagem = ex.Message,
                    // Tipo de erro para identificação programática
                    erro = "VALIDATION_ERROR"
                });
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new 
                { 
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao editar endereço.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 27.5: DELETE /{enderecoId}
        // ENDPOINT: DELETE /api/clientes/{clienteId}/enderecos/{enderecoId}
        // RESPONSABILIDADE: Deletar um endereço de um cliente (soft delete)
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 204 No Content se bem-sucedido ou 404/400
        // NOTA: Implementa Soft Delete - dados não são removidos do BD
        // ====================================================================
        [HttpDelete("{enderecoId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeletarEndereco(
            // ID do cliente proprietário (vem da URL)
            [FromRoute] Guid clienteId,
            // ID do endereço a deletar (vem da URL)
            [FromRoute] Guid enderecoId)
        {
            try
            {
                // Valida se o clienteId é válido (não é Guid vazio)
                if (clienteId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do cliente é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CLIENT_ID_FORMAT"
                    });
                }

                // Valida se o enderecoId é válido (não é Guid vazio)
                if (enderecoId == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o ID do endereço é inválido
                    return BadRequest(new 
                    { 
                        // Mensagem descritiva do erro
                        mensagem = "ID do endereço inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_ENDERECO_ID_FORMAT"
                    });
                }

                // Busca o endereço no banco de dados com validações de propriedade
                var endereco = await _context.Enderecos
                    .Where(e => 
                        e.Id == enderecoId && 
                        e.ClienteId == clienteId && 
                        e.Ativo)
                    .FirstOrDefaultAsync();

                // Verifica se o endereço foi encontrado
                if (endereco == null)
                {
                    // Retorna 404 Not Found indicando que o endereço não existe
                    return NotFound(new 
                    { 
                        // Mensagem informando que o endereço não foi encontrado
                        mensagem = $"Endereço com ID {enderecoId} não encontrado para o cliente {clienteId}.",
                        // Tipo de erro para identificação programática
                        erro = "ENDERECO_NOT_FOUND",
                        // IDs solicitados para referência
                        clienteId = clienteId,
                        enderecoId = enderecoId
                    });
                }

                // Chama o método de domínio DeletarLogicamente() para marcar como inativo
                // Este método implementa soft delete (Ativo = false)
                endereco.DeletarLogicamente();

                // Salva as mudanças no banco de dados
                await _context.SaveChangesAsync();

                // Retorna 204 No Content (sucesso sem retornar conteúdo)
                // Status 204 é apropriado para DELETE bem-sucedido
                return NoContent();
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new 
                { 
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao deletar endereço.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }
    }
}
