namespace NexusEcommerce.Usuario.Application.DTOs;

// Response: O que devolvemos para o mundo externo
public record ClienteResponseDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string CpfFormatado,
    string Role = "Cliente"  // Papel do usuário (Cliente, Moderador, Administrador)
);

// Request: Editar dados do cliente
// IMPORTANTE: Email é IMUTÁVEL após criação (vem do JWT Token)
public record EditarClienteRequestDto(
    string NomeCompleto
);

// Request: Validação de CEP (antes de completar perfil)
public record ValidarCepRequestDto(
    string Cep
);

// Response: Resultado da validação de CEP
// Pode ser:
// 1. CEP válido com endereço completo (Logradouro, Bairro, etc)
// 2. CEP válido mas sem endereço específico (apenas cidade/UF) - requer dados manuais
public record ValidarCepResponseDto(
    bool Valido,                              // CEP existe e é válido
    string Cep,                               // CEP formatado
    string? Logradouro,                       // Null se não tem endereço específico
    string? Bairro,                           // Null se não tem endereço específico
    string Localidade,                        // Sempre tem (é a cidade)
    string Uf,                                // Sempre tem
    bool PrecisaDadosManual,                  // True se não tem Logradouro/Bairro
    string? Mensagem                          // Mensagem informando se precisa dados manuais
);

// Request: O que precisamos para completar o perfil
public record CompletarPerfilDto(
    string NomeCompleto,
    string Cpf,
    string Cep,
    string NumeroEndereco,
    string? Logradouro = null,                // Opcional: se foi preenchido manualmente
    string? Bairro = null,                    // Opcional: se foi preenchido manualmente
    string? Localidade = null,                // Opcional: se CEP não retornou (dados manuais)
    string? Uf = null                         // Opcional: se CEP não retornou (dados manuais)
);

// Contrato de Endereço (Vindo de serviços externos como ViaCEP)
public record EnderecoDto(
    string Cep,
    string Logradouro,
    string Bairro,
    string Localidade,
    string Uf
);