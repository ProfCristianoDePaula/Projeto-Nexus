using System.Net.Http.Json;
using System.Text.Json.Serialization;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;

namespace NexusEcommerce.Usuario.Infrastructure.Services;

// O Primary Constructor (HttpClient httpClient) injeta automaticamente o client
// que configuramos no Program.cs
public class ViaCepService(HttpClient httpClient) : IConsultaCepService
{
    public async Task<EnderecoDto?> BuscarEnderecoPorCepAsync(string cep)
    {
        try
        {
            // 1. Limpeza de dados: remove o "-" se o front-end mandar "14800-000"
            var cepLimpo = new string(cep.Where(char.IsDigit).ToArray());

            if (cepLimpo.Length != 8) return null;

            // 2. Chamada Externa (I/O)
            // Adiciona timeout para evitar travamentos
            using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(5));

            var resposta = await httpClient
                .GetFromJsonAsync<ViaCepResponse>(
                    $"https://viacep.com.br/ws/{cepLimpo}/json/",
                    cancellationToken: cts.Token);

            // 3. Validação de retorno (O ViaCEP retorna erro=true se o CEP não existir)
            if (resposta is null || resposta.Erro) return null;

            // 4. Tradução (A Camada Anticorrupção em ação)
            // Garante que strings vazias sejam preservadas (não convertidas para null)
            return new EnderecoDto(
                resposta.Cep ?? "",                  // Preserva formato do CEP
                resposta.Logradouro ?? "",           // Pode estar vazio (ex: CEP de cidade)
                resposta.Bairro ?? "",               // Pode estar vazio
                resposta.Localidade ?? "Desconhecida",
                resposta.Uf ?? "");
        }
        catch (HttpRequestException ex)
        {
            // Erro de conexão, ViaCEP indisponível, erro 500, etc
            // Retorna null para indicar que não conseguiu consultar
            System.Diagnostics.Debug.WriteLine($"ViaCepService - HttpRequestException: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            // Timeout na requisição
            System.Diagnostics.Debug.WriteLine($"ViaCepService - Timeout: {ex.Message}");
            return null;
        }
        catch (System.Text.Json.JsonException ex)
        {
            // Erro ao deserializar JSON - resposta inesperada do ViaCEP
            System.Diagnostics.Debug.WriteLine($"ViaCepService - JsonException: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            // Qualquer outro erro - falha segura (nunca lança exception)
            System.Diagnostics.Debug.WriteLine($"ViaCepService - Exception geral ({ex.GetType().Name}): {ex.Message}");
            return null;
        }
    }

    // DTO Interno: A Application não precisa (e nem deve) saber que isso existe.
    // Ele espelha exatamente o JSON do ViaCEP.
    // IMPORTANTE: ViaCEP retorna "erro": "true" como STRING, não como boolean
    // Exemplo: { "erro": "true" } - por isso usamos uma classe customizada
    private class ViaCepResponse
    {
        [JsonPropertyName("cep")]
        public string? Cep { get; set; }

        [JsonPropertyName("logradouro")]
        public string? Logradouro { get; set; }

        [JsonPropertyName("bairro")]
        public string? Bairro { get; set; }

        [JsonPropertyName("localidade")]
        public string? Localidade { get; set; }

        [JsonPropertyName("uf")]
        public string? Uf { get; set; }

        [JsonPropertyName("erro")]
        public string? ErroRaw { get; set; }

        [JsonIgnore]
        public bool Erro
        {
            get
            {
                if (string.IsNullOrEmpty(ErroRaw))
                    return false;
                return ErroRaw.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}