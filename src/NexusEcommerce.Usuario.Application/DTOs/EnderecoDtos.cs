using NexusEcommerce.Usuario.Domain.Enums;

namespace NexusEcommerce.Usuario.Application.DTOs;

/// <summary>
/// PASSO 20: DTOs para Endereco
/// 
/// DTO = Data Transfer Object
/// Responsável por transferir dados entre camadas (API ↔ Application ↔ Domain)
/// 
/// BENEFÍCIOS:
/// • Não expõe a entidade do domínio (Cliente e Endereco)
/// • Controla exatamente quais dados são enviados/recebidos
/// • Permite mapear dados (ex: convertem enum para int/string)
/// • Valida entrada do usuário (Data Annotations)
/// 
/// FLUXO DE UMA REQUISIÇÃO:
/// ────────────────────────
/// 1. Frontend envia JSON
/// 2. API desserializa para InputModel/Dto
/// 3. Controller valida via [Required], [StringLength], etc
/// 4. Service transforma em Entidade (Cliente/Endereco)
/// 5. Service persiste no BD
/// 6. Service transforma Entidade em ResponseDto
/// 7. API serializa ResponseDto para JSON
/// 8. Frontend recebe JSON
/// </summary>

// ============================================================================
// REQUEST DTOS (do que vem da API)
// ============================================================================

/// <summary>
/// PASSO 20: Criar novo endereço
/// 
/// Campos:
/// • Tipo: TipoEndereco (0=Residencial, 1=Comercial, 2=Cobranca, 3=Entrega, 4=Outro)
/// • Cep: String com 8+ dígitos
/// • Logradouro: Rua/Avenida/etc (obrigatório)
/// • Bairro: Obrigatório
/// • Cidade: Obrigatório
/// • Estado: UF com 2 caracteres (SP, RJ, etc)
/// • Numero: Número do imóvel (obrigatório)
/// • Complemento: (opcional) Apto, Sala, etc
/// • EhPrincipal: (opcional, padrão false) Marcar como principal?
/// 
/// EXEMPLO DE USO NO FRONTEND:
/// ```javascript
/// const novoEndereco = {
///   tipo: 3,  // Entrega
///   cep: "01310100",
///   logradouro: "Avenida Paulista",
///   bairro: "Bela Vista",
///   cidade: "São Paulo",
///   estado: "SP",
///   numero: "100",
///   complemento: "Apto 42",
///   ehPrincipal: true
/// };
/// 
/// const response = await fetch("/api/clientes/{clienteId}/enderecos", {
///   method: "POST",
///   headers: { "Content-Type": "application/json" },
///   body: JSON.stringify(novoEndereco)
/// });
/// ```
/// </summary>
public record CriarEnderecoRequestDto(
    int Tipo,                    // TipoEndereco (0-4)
    string Cep,                  // "01310100"
    string Logradouro,           // "Avenida Paulista"
    string Bairro,               // "Bela Vista"
    string Cidade,               // "São Paulo"
    string Estado,               // "SP"
    string Numero,               // "100"
    string? Complemento = null,  // "Apto 42" (opcional)
    bool EhPrincipal = false     // true/false (padrão: false)
);

/// <summary>
/// PASSO 20: Editar endereço existente
/// 
/// Basicamente igual ao CriarEnderecoRequestDto
/// porque editamos todos os campos de uma vez (não patch parcial)
/// </summary>
public record EditarEnderecoRequestDto(
    int Tipo,
    string Cep,
    string Logradouro,
    string Bairro,
    string Cidade,
    string Estado,
    string Numero,
    string? Complemento = null,
    bool EhPrincipal = false
);

/// <summary>
/// PASSO 20: Buscar endereço por ID
/// 
/// Não precisa de DTO, apenas o ID na URL:
/// GET /api/clientes/{clienteId}/enderecos/{enderecoId}
/// </summary>

// ============================================================================
// RESPONSE DTOS (do que volta da API)
// ============================================================================

/// <summary>
/// PASSO 20: Resposta ao obter/criar/editar endereço
/// 
/// Retorna todos os dados do endereço (sem dados sensíveis)
/// </summary>
public record EnderecoResponseDto(
    Guid Id,
    Guid ClienteId,
    int Tipo,                              // TipoEndereco como int
    string TipoNome,                       // "Entrega" (nome amigável)
    string Cep,
    string Logradouro,
    string Bairro,
    string Cidade,
    string Estado,
    string Numero,
    string? Complemento,
    bool EhPrincipal,
    bool Ativo,
    DateTime DataCriacao,
    DateTime DataAtualizacao
);

/// <summary>
/// PASSO 23: Resposta ao listar endereços do cliente
/// 
/// Usada em paginação e listagens
/// Contém mesmos dados que EnderecoResponseDto
/// mas será usada em coleções
/// </summary>
public record EnderecoListaDto(
    Guid Id,
    int Tipo,
    string TipoNome,
    string Logradouro,
    string Numero,
    string Cidade,
    string Estado,
    bool EhPrincipal,
    DateTime DataCriacao
);

/// <summary>
/// PASSO 27: Resposta ao deletar endereço
/// 
/// Confirma a deleção com mensagem
/// </summary>
public record DeletarEnderecoResponseDto(
    bool Sucesso,
    string Mensagem,
    DateTime DataDeleção
);
