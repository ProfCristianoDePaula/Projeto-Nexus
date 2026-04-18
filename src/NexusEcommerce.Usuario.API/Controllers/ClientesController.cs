// ============================================================================
// CLASSE: ClientesController
// RESPONSABILIDADE: Controlador REST que expõe endpoints para CRUD de Clientes
// ARQUITETURA: API Layer (Presentation) - Comunica com Application Layer
// PADRÃO: RESTful API com status HTTP apropriados e tratamento de erros
// ============================================================================
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;

namespace NexusEcommerce.Usuario.API.Controllers
{
    // ========================================================================
    // ROTA DA API: /api/clientes
    // DESCRIÇÃO: Todos os endpoints de clientes começam com este prefixo
    // ========================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class ClientesController : ControllerBase
    {
        // ====================================================================
        // PROPRIEDADE: _clienteService
        // TIPO: IClienteService
        // RESPONSABILIDADE: Interface da camada de aplicação que implementa 
        //                   toda a lógica de negócio relacionada a Clientes
        // INJEÇÃO: Via construtor (Dependency Injection)
        // ====================================================================
        private readonly IClienteService _clienteService;

        // ====================================================================
        // PROPRIEDADE: _viaCepService
        // TIPO: IConsultaCepService
        // RESPONSABILIDADE: Interface para consultar CEP via ViaCEP API
        //                   Valida e completa endereços automaticamente
        // INJEÇÃO: Via construtor (Dependency Injection)
        // ====================================================================
        private readonly IConsultaCepService _viaCepService;

        // ====================================================================
        // CONSTRUTOR: ClientesController
        // RESPONSABILIDADE: Inicializar o controlador com as dependências
        //                   necessárias (Injeção de Dependência)
        // ====================================================================
        public ClientesController(IClienteService clienteService, IConsultaCepService viaCepService)
        {
            // Atribui o serviço de cliente injetado à propriedade privada da classe
            _clienteService = clienteService;
            // Atribui o serviço de CEP injetado à propriedade privada da classe
            _viaCepService = viaCepService;
        }

        // ====================================================================
        // MÉTODOS ANTIGOS (PASSOS 16-17): Manutenção dos endpoints existentes
        // ====================================================================

        // ====================================================================
        // PASSO 16: POST /registrar
        // ENDPOINT: POST /api/clientes/registrar
        // RESPONSABILIDADE: Registrar um novo cliente com perfil completo
        // AUTENTICAÇÃO: Não requerida (endpoint público para novo cadastro)
        // RETORNO: 201 Created com dados do cliente criado ou 400/409
        // CORPO: CompletarPerfilDto com nome, cpf, cep, número e opcionalmente endereço manual
        // ====================================================================
        [HttpPost("registrar")]
        [Authorize] // Este endpoint REQUER autenticação via JWT Token
        [ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Registrar(
            // Dados para criar o cliente completo (vem do corpo da requisição)
            [FromBody] CompletarPerfilDto dto)
        {
            try
            {
                // Valida se o objeto dto é nulo
                if (dto == null)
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

                // Obtém o IdentityId do usuário autenticado via Token JWT
                // Tenta primeiro "sub" (padrão OAuth2), depois "nameidentifier" (padrão .NET)
                var identityId = User?.FindFirst("sub")?.Value
                    ?? User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrWhiteSpace(identityId))
                {
                    // Token inválido ou identificador não presente
                    return Unauthorized(new
                    {
                        mensagem = "Token inválido. Identificador do usuário (sub ou nameidentifier) não encontrado.",
                        erro = "INVALID_TOKEN_IDENTITY"
                    });
                }

                // Obtém o Email do usuário autenticado via Token JWT
                // Claim "email" (ou "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")
                // NÃO é aceito do corpo da requisição - vem exclusivamente do Token
                var email = User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                if (string.IsNullOrWhiteSpace(email))
                {
                    // Token não contém claim de email - usuário não está corretamente autenticado
                    return Unauthorized(new
                    {
                        mensagem = "Email não encontrado no token. Usuário não está corretamente autenticado.",
                        erro = "EMAIL_NOT_IN_TOKEN"
                    });
                }

                // Valida se todos os campos obrigatórios estão preenchidos
                if (string.IsNullOrWhiteSpace(dto.NomeCompleto) ||
                    string.IsNullOrWhiteSpace(dto.Cpf) ||
                    string.IsNullOrWhiteSpace(dto.Cep) ||
                    string.IsNullOrWhiteSpace(dto.NumeroEndereco))
                {
                    // Retorna 400 Bad Request indicando campos obrigatórios faltando
                    return BadRequest(new
                    {
                        // Mensagem explicando quais campos são obrigatórios
                        mensagem = "Todos os campos básicos são obrigatórios: NomeCompleto, CPF, CEP, NumeroEndereco",
                        // Tipo de erro para identificação programática
                        erro = "REQUIRED_FIELDS_MISSING"
                    });
                }

                // Se nenhum dos dados manuais foi preenchido, tenta buscar no ViaCEP
                if (string.IsNullOrWhiteSpace(dto.Logradouro) ||
                    string.IsNullOrWhiteSpace(dto.Bairro) ||
                    string.IsNullOrWhiteSpace(dto.Localidade) ||
                    string.IsNullOrWhiteSpace(dto.Uf))
                {
                    // Valida e completa endereço via ViaCEP
                    var cepLimpo = dto.Cep.Replace("-", "").Replace(".", "").Trim();

                    // Consulta o endereço no ViaCEP
                    var enderecoCep = await _viaCepService.BuscarEnderecoPorCepAsync(cepLimpo);

                    // Se ViaCEP retornar dados, completa o DTO
                    if (enderecoCep != null)
                    {
                        // Atribui os dados do ViaCEP (usando reflexão simples para copiar dados)
                        dto = dto with
                        {
                            Logradouro = enderecoCep.Logradouro,
                            Bairro = enderecoCep.Bairro,
                            Localidade = enderecoCep.Localidade,
                            Uf = enderecoCep.Uf
                        };
                    }
                    else if (string.IsNullOrWhiteSpace(dto.Logradouro) ||
                             string.IsNullOrWhiteSpace(dto.Bairro) ||
                             string.IsNullOrWhiteSpace(dto.Localidade) ||
                             string.IsNullOrWhiteSpace(dto.Uf))
                    {
                        // Se ViaCEP não achou e dados manuais não foram preenchidos, retorna erro
                        return BadRequest(new
                        {
                            // Mensagem indicando que dados de endereço precisam ser preenchidos
                            mensagem = "CEP não encontrado no ViaCEP. Preencha os dados manuais: Logradouro, Bairro, Localidade e UF.",
                            // Tipo de erro para identificação programática
                            erro = "CEP_NOT_FOUND_MANUAL_REQUIRED",
                            // CEP solicitado para referência
                            cep = dto.Cep
                        });
                    }
                }

                // Chama o serviço para criar o cliente com os dados completos
                // Email vem do Token JWT (User.Identity), NÃO do corpo da requisição
                // Isso previne que um usuário tente registrar com email de outra pessoa
                var novoCliente = await _clienteService.CriarClienteAsync(
                    // IdentityId do usuário autenticado (vem do claim "sub" do token)
                    identityId,
                    // Email do usuário autenticado (vem do claim "email" do token)
                    email,
                    // DTO com todos os dados do cliente (NEM sempre inclui email - vem do token)
                    dto
                );

                // Retorna 201 Created com a URL do novo recurso e dados do cliente
                return CreatedAtAction(
                    // Nome da ação para a URL (ObterPorIdentityId, que busca por IdentityId)
                    nameof(ObterPorIdentityId),
                    // Valores para construir a rota
                    new { identityId = identityId },
                    // Body da resposta (dados do cliente criado)
                    novoCliente);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao registrar cliente.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 17: POST /validar-cep
        // ENDPOINT: POST /api/clientes/validar-cep
        // RESPONSABILIDADE: Validar CEP e retornar dados de endereço
        // AUTENTICAÇÃO: Não requerida (endpoint público para validação)
        // RETORNO: 200 OK com dados do endereço ou 400/404
        // CORPO: ValidarCepRequestDto com o CEP a validar
        // ====================================================================
        [HttpPost("validar-cep")]
        [AllowAnonymous] // Este endpoint é público para permitir validação de CEP
        [ProducesResponseType(typeof(ValidarCepResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ValidarCep(
            // CEP a validar (vem do corpo da requisição)
            [FromBody] ValidarCepRequestDto request)
        {
            try
            {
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

                // Valida se o CEP foi informado e não é vazio/nulo
                if (string.IsNullOrWhiteSpace(request.Cep))
                {
                    // Retorna 400 Bad Request indicando que o CEP é obrigatório
                    return BadRequest(new
                    {
                        // Mensagem explicando o que falta
                        mensagem = "CEP é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "CEP_REQUIRED"
                    });
                }

                // Remove caracteres não numéricos do CEP (como hífens)
                // CEP esperado: "01310100" ou "01310-100"
                var cepLimpo = request.Cep.Replace("-", "").Replace(".", "").Trim();

                // Valida se o CEP tem exatamente 8 dígitos
                if (cepLimpo.Length != 8 || !cepLimpo.All(char.IsDigit))
                {
                    // Retorna 400 Bad Request indicando que o CEP tem formato inválido
                    return BadRequest(new
                    {
                        // Mensagem sobre o formato inválido
                        mensagem = "CEP inválido. Deve conter 8 dígitos (ex: 01310100).",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CEP_FORMAT",
                        // CEP fornecido para referência
                        cepFornecido = request.Cep
                    });
                }

                // Chama o serviço ViaCEP para buscar e completar os dados do CEP
                // Retorna EnderecoDto com dados do endereço ou null se não encontrado
                var resultado = await _viaCepService.BuscarEnderecoPorCepAsync(cepLimpo);

                // Verifica se a consulta retornou um resultado válido
                if (resultado == null)
                {
                    // Retorna 404 Not Found indicando que o CEP não foi encontrado
                    return NotFound(new
                    {
                        // Mensagem informando que o CEP não existe
                        mensagem = $"CEP {request.Cep} não encontrado na base de dados.",
                        // Tipo de erro para identificação programática
                        erro = "CEP_NOT_FOUND",
                        // CEP solicitado para referência
                        cep = request.Cep
                    });
                }

                // Retorna 200 OK com os dados do endereço encontrado
                // Mapeia EnderecoDto para ValidarCepResponseDto para manter compatibilidade
                var response = new ValidarCepResponseDto(
                    Valido: true,
                    Cep: resultado.Cep,
                    Logradouro: resultado.Logradouro,
                    Bairro: resultado.Bairro,
                    Localidade: resultado.Localidade,
                    Uf: resultado.Uf,
                    PrecisaDadosManual: false,
                    Mensagem: "CEP encontrado com sucesso. Dados preenchidos automaticamente."
                );

                return Ok(response);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao validar CEP.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // MÉTODOS NOVOS (PASSOS 21-26): Novos endpoints de CRUD
        // ====================================================================

        // ====================================================================
        // PASSO 21: GET /{id}
        // ENDPOINT: GET /api/clientes/{id}
        // RESPONSABILIDADE: Obter um cliente específico pelo seu ID
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com dados do cliente ou 404 Not Found
        // ====================================================================
        [HttpGet("{id}")]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObterPorId([FromRoute] Guid id)
        {
            try
            {
                // Valida se o ID é válido (não é Guid vazio)
                if (id == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o parâmetro é inválido
                    return BadRequest(new
                    {
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_ID_FORMAT"
                    });
                }

                // Chama o serviço para buscar o cliente no banco de dados
                // Retorna ClienteResponseDto ou null se não encontrado
                var cliente = await _clienteService.ObterPorIdAsync(id);

                // Verifica se o cliente foi encontrado
                if (cliente == null)
                {
                    // Retorna 404 Not Found indicando que o cliente não existe
                    return NotFound(new
                    {
                        // Mensagem informando que o cliente não foi encontrado
                        mensagem = $"Cliente com ID {id} não encontrado.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND",
                        // Retorna o ID solicitado para referência
                        clienteId = id
                    });
                }

                // Retorna 200 OK com os dados completos do cliente
                return Ok(cliente);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao obter cliente.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // MÉTODO AUXILIAR: GET por IdentityId
        // ENDPOINT: GET /api/clientes/identidade/{identityId}
        // RESPONSABILIDADE: Obter um cliente pelo seu IdentityId
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com dados do cliente ou 404 Not Found
        // ====================================================================
        [HttpGet("identidade/{identityId}")]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObterPorIdentityId([FromRoute] string identityId)
        {
            try
            {
                // Valida se o identityId foi informado e não é vazio/nulo
                if (string.IsNullOrWhiteSpace(identityId))
                {
                    // Retorna 400 Bad Request indicando que o parâmetro é inválido
                    return BadRequest(new
                    {
                        // Mensagem descritiva do erro
                        mensagem = "IdentityId é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_IDENTITY_ID"
                    });
                }

                // Chama o serviço para buscar o cliente pelo IdentityId
                var cliente = await _clienteService.ObterPorIdentityIdAsync(identityId);

                // Verifica se o cliente foi encontrado
                if (cliente == null)
                {
                    // Retorna 404 Not Found indicando que o cliente não existe
                    return NotFound(new
                    {
                        // Mensagem informando que o cliente não foi encontrado
                        mensagem = $"Cliente com IdentityId {identityId} não encontrado.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND_BY_IDENTITY_ID",
                        // IdentityId solicitado para referência
                        identityId = identityId
                    });
                }

                // Retorna 200 OK com os dados completos do cliente
                return Ok(cliente);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao obter cliente por IdentityId.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 22: GET /email/{email}
        // ENDPOINT: GET /api/clientes/email/{email}
        // RESPONSABILIDADE: Obter um cliente pelo seu email
        // AUTENTICAÇÃO: Não requerida (público - permite busca por email)
        // RETORNO: 200 OK com dados do cliente ou 404 Not Found
        // NOTA: Este endpoint é público para permitir verificação de email
        // ====================================================================
        [HttpGet("email/{email}")]
        [AllowAnonymous] // Este endpoint não requer autenticação
        [ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ObterPorEmail([FromRoute] string email)
        {
            try
            {
                // Valida se o email foi informado e não é vazio/nulo
                if (string.IsNullOrWhiteSpace(email))
                {
                    // Retorna 400 Bad Request indicando que o email é obrigatório
                    return BadRequest(new
                    {
                        // Mensagem explicando o que falta
                        mensagem = "Email é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "EMAIL_REQUIRED"
                    });
                }

                // Valida formato básico de email (contém @ e .)
                if (!email.Contains("@") || !email.Contains("."))
                {
                    // Retorna 400 Bad Request indicando que o formato do email é inválido
                    return BadRequest(new
                    {
                        // Mensagem sobre o formato inválido
                        mensagem = "Formato de email inválido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_EMAIL_FORMAT",
                        // Email fornecido para referência
                        email = email
                    });
                }

                // Chama o serviço para buscar o cliente pelo email
                var cliente = await _clienteService.ObterPorEmailAsync(email);

                // Verifica se o cliente foi encontrado
                if (cliente == null)
                {
                    // Retorna 404 Not Found se nenhum cliente com esse email existe
                    return NotFound(new
                    {
                        // Mensagem informando que nenhum cliente foi encontrado com esse email
                        mensagem = $"Nenhum cliente encontrado com o email '{email}'.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND_BY_EMAIL",
                        // Email solicitado para referência
                        email = email
                    });
                }

                // Retorna 200 OK com os dados do cliente encontrado
                return Ok(cliente);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao obter cliente por email.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 23: GET com paginação
        // ENDPOINT: GET /api/clientes?pageNumber=1&pageSize=10
        // RESPONSABILIDADE: Listar todos os clientes com paginação
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com lista paginada de clientes
        // PARÂMETROS: pageNumber (página atual), pageSize (itens por página)
        // ====================================================================
        [HttpGet]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(typeof(PaginatedResponse<ClienteListaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Listar(
            // Parâmetro de query para o número da página (padrão: 1)
            [FromQuery] int pageNumber = 1,
            // Parâmetro de query para o tamanho da página (padrão: 10)
            [FromQuery] int pageSize = 10)
        {
            try
            {
                // Valida se o número da página é válido (deve ser maior ou igual a 1)
                if (pageNumber < 1)
                {
                    // Retorna 400 Bad Request indicando que o pageNumber é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando o requisito
                        mensagem = "Número da página deve ser maior ou igual a 1.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_PAGE_NUMBER",
                        // Valor fornecido para referência
                        pageNumber = pageNumber
                    });
                }

                // Valida se o tamanho da página é válido (deve estar entre 1 e 100)
                if (pageSize < 1 || pageSize > 100)
                {
                    // Retorna 400 Bad Request indicando que o pageSize é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando os limites
                        mensagem = "Tamanho da página deve estar entre 1 e 100.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_PAGE_SIZE",
                        // Valores fornecidos para referência
                        pageSize = pageSize,
                        // Valores aceitos
                        minimo = 1,
                        maximo = 100
                    });
                }

                // Chama o serviço para obter a lista paginada de clientes
                var resultado = await _clienteService.ListarComPaginacaoAsync(pageNumber, pageSize);

                // Verifica se o resultado é nulo (não deveria acontecer, mas por segurança)
                if (resultado == null)
                {
                    // Retorna erro interno se o serviço retornar nulo
                    return StatusCode(500, new
                    {
                        // Mensagem de erro
                        mensagem = "Erro ao processar listagem de clientes.",
                        // Tipo de erro para identificação programática
                        erro = "UNEXPECTED_NULL_RESULT"
                    });
                }

                // Retorna 200 OK com a resposta paginada
                return Ok(resultado);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao listar clientes.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 24: PUT /{id}
        // ENDPOINT: PUT /api/clientes/{id}
        // RESPONSABILIDADE: Editar os dados de um cliente existente (apenas nome)
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com dados atualizados ou 404/400
        // CORPO DA REQUISIÇÃO: EditarClienteRequestDto com o novo nome
        // IMPORTANTE: Email é IMUTÁVEL - definido no registro via JWT Token, não pode ser alterado
        // ====================================================================
        [HttpPut("{id}")]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(typeof(ClienteResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Editar(
            // ID do cliente a ser editado (vem da URL)
            [FromRoute] Guid id,
            // Dados para atualizar (vem do corpo da requisição em formato JSON)
            [FromBody] EditarClienteRequestDto request)
        {
            try
            {
                // Valida se o ID é válido (não é Guid vazio)
                if (id == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o parâmetro é inválido
                    return BadRequest(new
                    {
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_ID_FORMAT"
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

                // Valida se o NomeCompleto foi fornecido e não é vazio
                if (string.IsNullOrWhiteSpace(request.NomeCompleto))
                {
                    // Retorna 400 Bad Request indicando que o nome é obrigatório
                    return BadRequest(new
                    {
                        // Mensagem explicando o campo obrigatório
                        mensagem = "Nome completo é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "NOME_COMPLETO_REQUIRED"
                    });
                }

                // IMPORTANTE: Email é IMUTÁVEL após criação
                // Email vem do JWT Token no registro e não pode ser alterado
                // Se o cliente enviou email no corpo da requisição, é ignorado

                // Chama o serviço para editar apenas o nome do cliente
                // Email não é passado - é imutável
                var clienteAtualizado = await _clienteService.EditarAsync(id, request.NomeCompleto);

                // Verifica se o cliente foi encontrado e atualizado
                if (clienteAtualizado == null)
                {
                    // Retorna 404 Not Found indicando que o cliente não existe
                    return NotFound(new
                    {
                        // Mensagem informando que o cliente não foi encontrado
                        mensagem = $"Cliente com ID {id} não encontrado.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND",
                        // ID solicitado para referência
                        clienteId = id
                    });
                }

                // Retorna 200 OK com os dados atualizados do cliente
                return Ok(clienteAtualizado);
            }
            catch (ArgumentException ex)
            {
                // Captura exceções de argumento inválido lançadas pelo serviço
                return BadRequest(new
                {
                    // Mensagem de erro do argumento inválido
                    mensagem = ex.Message,
                    // Tipo de erro para identificação programática
                    erro = "INVALID_ARGUMENT"
                });
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao editar cliente.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 25: DELETE /{id}
        // ENDPOINT: DELETE /api/clientes/{id}
        // RESPONSABILIDADE: Deletar um cliente (soft delete - marca como inativo)
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 204 No Content se bem-sucedido ou 404/400
        // NOTA: Implementa Soft Delete - dados não são removidos do BD
        // ====================================================================
        [HttpDelete("{id}")]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Deletar([FromRoute] Guid id)
        {
            try
            {
                // Valida se o ID é válido (não é Guid vazio)
                if (id == Guid.Empty)
                {
                    // Retorna 400 Bad Request indicando que o parâmetro é inválido
                    return BadRequest(new
                    {
                        // Mensagem descritiva do erro
                        mensagem = "ID do cliente inválido. Deve ser um Guid válido.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_ID_FORMAT"
                    });
                }

                // Primeiro, verifica se o cliente existe antes de deletar
                var clienteExistente = await _clienteService.ObterPorIdAsync(id);

                // Verifica se o cliente foi encontrado
                if (clienteExistente == null)
                {
                    // Retorna 404 Not Found indicando que o cliente não existe
                    return NotFound(new
                    {
                        // Mensagem informando que o cliente não foi encontrado
                        mensagem = $"Cliente com ID {id} não encontrado.",
                        // Tipo de erro para identificação programática
                        erro = "CLIENTE_NOT_FOUND",
                        // ID solicitado para referência
                        clienteId = id
                    });
                }

                // Chama o serviço para deletar o cliente (soft delete)
                await _clienteService.DeletarClienteAsync(id);

                // Retorna 204 No Content (sucesso sem retornar conteúdo)
                return NoContent();
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao deletar cliente.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message
                });
            }
        }

        // ====================================================================
        // PASSO 26: GET /buscar
        // ENDPOINT: GET /api/clientes/buscar?termo=valor&pageNumber=1&pageSize=10
        // RESPONSABILIDADE: Buscar clientes por múltiplos critérios (nome, email, cpf)
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com resultados paginados ou 400
        // PARÂMETROS: termo (obrigatório), pageNumber, pageSize
        // ====================================================================
        [HttpGet("buscar")]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(typeof(PaginatedResponse<ClienteListaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Buscar(
            // Parâmetro de query com o termo a buscar (pode ser nome, email ou CPF)
            [FromQuery] string termo,
            // Parâmetro de query para o número da página (padrão: 1)
            [FromQuery] int pageNumber = 1,
            // Parâmetro de query para o tamanho da página (padrão: 10)
            [FromQuery] int pageSize = 10)
        {
            try
            {
                // Valida se o termo de busca foi fornecido e não é vazio
                if (string.IsNullOrWhiteSpace(termo))
                {
                    // Retorna 400 Bad Request indicando que o termo é obrigatório
                    return BadRequest(new
                    {
                        // Mensagem explicando o campo obrigatório
                        mensagem = "Termo de busca é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "TERMO_REQUIRED"
                    });
                }

                // Valida se o termo tem comprimento mínimo (evita buscas muito genéricas)
                if (termo.Length < 2)
                {
                    // Retorna 400 Bad Request indicando que o termo é muito curto
                    return BadRequest(new
                    {
                        // Mensagem explicando o tamanho mínimo
                        mensagem = "Termo de busca deve ter no mínimo 2 caracteres.",
                        // Tipo de erro para identificação programática
                        erro = "TERMO_TOO_SHORT",
                        // Comprimento fornecido para referência
                        comprimento = termo.Length,
                        // Comprimento mínimo requerido
                        minimo = 2
                    });
                }

                // Valida se o número da página é válido (deve ser maior ou igual a 1)
                if (pageNumber < 1)
                {
                    // Retorna 400 Bad Request indicando que o pageNumber é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando o requisito
                        mensagem = "Número da página deve ser maior ou igual a 1.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_PAGE_NUMBER",
                        // Valor fornecido para referência
                        pageNumber = pageNumber
                    });
                }

                // Valida se o tamanho da página é válido (deve estar entre 1 e 100)
                if (pageSize < 1 || pageSize > 100)
                {
                    // Retorna 400 Bad Request indicando que o pageSize é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando os limites
                        mensagem = "Tamanho da página deve estar entre 1 e 100.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_PAGE_SIZE",
                        // Valores fornecidos para referência
                        pageSize = pageSize,
                        // Valores aceitos
                        minimo = 1,
                        maximo = 100
                    });
                }

                // Chama o serviço para buscar clientes com o termo especificado
                var resultado = await _clienteService.BuscarAsync(termo, pageNumber, pageSize);

                // Verifica se o resultado é nulo (não deveria acontecer, mas por segurança)
                if (resultado == null)
                {
                    // Retorna erro interno se o serviço retornar nulo
                    return StatusCode(500, new
                    {
                        // Mensagem de erro
                        mensagem = "Erro ao processar busca de clientes.",
                        // Tipo de erro para identificação programática
                        erro = "UNEXPECTED_NULL_RESULT"
                    });
                }

                // Retorna 200 OK com a resposta paginada
                return Ok(resultado);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao buscar clientes.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message,
                    // Termo buscado para referência
                    termo = termo
                });
            }
        }

        // ====================================================================
        // PASSO 26B: GET /buscar-cpf
        // ENDPOINT: GET /api/clientes/buscar-cpf?cpf=valor&pageNumber=1&pageSize=10
        // RESPONSABILIDADE: Buscar cliente por CPF exato
        // AUTENTICAÇÃO: Requerida (Authorize)
        // RETORNO: 200 OK com resultado paginado ou 400
        // PARÂMETROS: cpf (obrigatório), pageNumber, pageSize
        // ====================================================================
        [HttpGet("buscar-cpf")]
        [Authorize] // Requer autenticação para este endpoint
        [ProducesResponseType(typeof(PaginatedResponse<ClienteListaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> BuscarPorCpf(
            // Parâmetro de query com o CPF a buscar (pode ser formatado ou não)
            [FromQuery] string cpf,
            // Parâmetro de query para o número da página (padrão: 1)
            [FromQuery] int pageNumber = 1,
            // Parâmetro de query para o tamanho da página (padrão: 10)
            [FromQuery] int pageSize = 10)
        {
            try
            {
                // Valida se o CPF foi fornecido e não é vazio
                if (string.IsNullOrWhiteSpace(cpf))
                {
                    // Retorna 400 Bad Request indicando que o CPF é obrigatório
                    return BadRequest(new
                    {
                        // Mensagem explicando o campo obrigatório
                        mensagem = "CPF é obrigatório.",
                        // Tipo de erro para identificação programática
                        erro = "CPF_REQUIRED"
                    });
                }

                // Normaliza o CPF (remove . e -)
                var cpfNormalizado = cpf.Replace(".", "").Replace("-", "").Trim();

                // Valida se o CPF tem comprimento correto (11 dígitos)
                if (cpfNormalizado.Length != 11 || !cpfNormalizado.All(char.IsDigit))
                {
                    // Retorna 400 Bad Request indicando que o CPF é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando o formato correto
                        mensagem = "CPF inválido. Deve conter 11 dígitos.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_CPF_FORMAT",
                        // CPF fornecido para referência
                        cpf = cpf,
                        // Formato esperado
                        formato_esperado = "123.456.789-00 ou 12345678900"
                    });
                }

                // Valida se o número da página é válido (deve ser maior ou igual a 1)
                if (pageNumber < 1)
                {
                    // Retorna 400 Bad Request indicando que o pageNumber é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando o requisito
                        mensagem = "Número da página deve ser maior ou igual a 1.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_PAGE_NUMBER",
                        // Valor fornecido para referência
                        pageNumber = pageNumber
                    });
                }

                // Valida se o tamanho da página é válido (deve estar entre 1 e 100)
                if (pageSize < 1 || pageSize > 100)
                {
                    // Retorna 400 Bad Request indicando que o pageSize é inválido
                    return BadRequest(new
                    {
                        // Mensagem explicando os limites
                        mensagem = "Tamanho da página deve estar entre 1 e 100.",
                        // Tipo de erro para identificação programática
                        erro = "INVALID_PAGE_SIZE",
                        // Valores fornecidos para referência
                        pageSize = pageSize,
                        // Valores aceitos
                        minimo = 1,
                        maximo = 100
                    });
                }

                // Chama o serviço para buscar cliente por CPF
                var resultado = await _clienteService.BuscarPorCpfAsync(cpfNormalizado, pageNumber, pageSize);

                // Verifica se o resultado é nulo (não deveria acontecer, mas por segurança)
                if (resultado == null)
                {
                    // Retorna erro interno se o serviço retornar nulo
                    return StatusCode(500, new
                    {
                        // Mensagem de erro
                        mensagem = "Erro ao processar busca por CPF.",
                        // Tipo de erro para identificação programática
                        erro = "UNEXPECTED_NULL_RESULT"
                    });
                }

                // Retorna 200 OK com a resposta paginada
                return Ok(resultado);
            }
            catch (Exception ex)
            {
                // Captura qualquer exceção não esperada durante a execução
                return StatusCode(500, new
                {
                    // Mensagem genérica de erro interno
                    mensagem = "Erro ao buscar cliente por CPF.",
                    // Detalhes do erro (em produção, seria removido por segurança)
                    erro = ex.Message,
                    // CPF buscado para referência
                    cpf = cpf
                });
            }
        }
    }
}
