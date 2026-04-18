# 🎯 PASSO 29: Integração com Serviços Externos - API de CEP

## 🎯 Objetivo

Integrar com **API externa de CEP** para validar e autocompletar endereços. Implementar HttpClient wrapper com tratamento de erros, retry policies e caching de respostas.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
├── Api/
│   └── Controllers/
│       └── CepController.cs                         ← CRIAR (endpoint de CEP)
│
└── Application/
    └── Services/
        ├── CepService.cs                             ← CRIAR (wrapper HTTPClient)
        └── ClienteService.cs                         ← MODIFICAR (integrar CEP)
```

---

## 📚 Conceito

### O que é Integração com API Externa?

```text
Seu Sistema (API Nexus)
        ↓
HTTPClient Request
        ↓
Serviço Externo (API CEP)
        ↓
HTTPClient Response
        ↓
Seu Sistema (processar dados)

Desafios:
❌ API pode cair
❌ Requisição pode timeout
❌ Dados podem ser inválidos
❌ Cada chamada demora (latência)
❌ API pode ter rate limit
```

### Padrões de Resiliência

```text
1. Retry Policy (Polly)
   GET /cep/01310100 → ❌ timeout
   Aguarde 100ms...
   GET /cep/01310100 → ❌ erro 500
   Aguarde 200ms...
   GET /cep/01310100 → ✅ sucesso

2. Circuit Breaker
   Chamadas falhando?
   ├─ Tentativa 1: ❌
   ├─ Tentativa 2: ❌
   ├─ Tentativa 3: ❌
   └─ Circuit aberto: 🔴 FALHE RÁPIDO!
   
3. Timeout
   GET /cep/01310100 → Esperando...
   5 segundos → TIMEOUT ⏱️
   Retorna erro: "API indisponível"

4. Caching
   GET /cep/01310100 → Cache (1ms) ✅
   GET /cep/01310100 → Cache (1ms) ✅
   GET /cep/01310100 → Cache (1ms) ✅
   TTL: 24 horas (CEP não muda)
```

### APIs Recomendadas de CEP

```text
1. ViaCEP (Gratuita, sem auth)
   https://viacep.com.br/ws/{cep}/json/
   
   Response:
   {
     "cep": "01310-100",
     "logradouro": "Avenida Paulista",
     "bairro": "Bela Vista",
     "localidade": "São Paulo",
     "uf": "SP",
     "ibge": "3550308",
     "gia": "",
     "ddd": "11",
     "siafi": "7107"
   }

2. BrasilAPI (Gratuita, sem auth, mais confiável)
   https://brasilapi.com.br/api/cep/v1/{cep}
   
3. PostmonAPI (Freemium, com limite)
   https://postmon.com.br/v1/cep/{cep}
```

---

## 🔍 Detalhes

### CEP Service - Wrapper HTTPClient

```csharp
// CepService.cs - Classe wrapper para API de CEP
public interface ICepService
{
    Task<EnderecoCompletado> GetByCepAsync(string cep);
}

public class CepService : ICepService
{
    private readonly HttpClient _httpClient;
    private readonly IDistributedCache _cache;
    private readonly ILogger<CepService> _logger;

    public CepService(HttpClient httpClient, IDistributedCache cache, ILogger<CepService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
    }

    public async Task<EnderecoCompletado> GetByCepAsync(string cep)
    {
        // 1️⃣ Validar formato
        if (string.IsNullOrWhiteSpace(cep))
            throw new ValidationException("CEP é obrigatório");

        // Remover formatação
        var cepLimpo = cep.Replace("-", "").Replace(".", "").Trim();
        if (!Regex.IsMatch(cepLimpo, @"^\d{8}$"))
            throw new ValidationException("CEP deve ter 8 dígitos");

        // 2️⃣ Verificar cache
        var cacheKey = $"cep_{cepLimpo}";
        var cached = await _cache.GetStringAsync(cacheKey);
        if (cached != null)
        {
            _logger.LogInformation("CEP encontrado em cache: {Cep}", cepLimpo);
            return JsonSerializer.Deserialize<EnderecoCompletado>(cached);
        }

        // 3️⃣ Chamar API externa
        try
        {
            var url = $"https://viacep.com.br/ws/{cepLimpo}/json/";
            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("CEP não encontrado: {Cep}", cepLimpo);
                throw new NotFoundException("CEP", cepLimpo);
            }

            var json = await response.Content.ReadAsStringAsync();
            var enderecoDto = JsonSerializer.Deserialize<CepResponse>(json);

            if (enderecoDto?.Erro == true)
            {
                _logger.LogWarning("CEP inválido: {Cep}", cepLimpo);
                throw new NotFoundException("CEP", cepLimpo);
            }

            // 4️⃣ Mapear para DTO de aplicação
            var enderecoCompletado = new EnderecoCompletado
            {
                Cep = $"{cepLimpo[..5]}-{cepLimpo[5..]}",
                Rua = enderecoDto.Logradouro,
                Bairro = enderecoDto.Bairro,
                Cidade = enderecoDto.Localidade,
                Estado = enderecoDto.Uf
            };

            // 5️⃣ Armazenar em cache (24 horas)
            await _cache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(enderecoCompletado),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
                }
            );

            _logger.LogInformation("CEP consultado com sucesso: {Cep}", cepLimpo);
            return enderecoCompletado;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro ao chamar API de CEP: {Cep}", cepLimpo);
            throw new ExternalApiException("API de CEP indisponível", ex);
        }
    }
}

// DTOs
public class CepResponse
{
    [JsonPropertyName("cep")]
    public string Cep { get; set; }

    [JsonPropertyName("logradouro")]
    public string Logradouro { get; set; }

    [JsonPropertyName("bairro")]
    public string Bairro { get; set; }

    [JsonPropertyName("localidade")]
    public string Localidade { get; set; }

    [JsonPropertyName("uf")]
    public string Uf { get; set; }

    [JsonPropertyName("erro")]
    public bool Erro { get; set; }
}

public class EnderecoCompletado
{
    public string Cep { get; set; }
    public string Rua { get; set; }
    public string Bairro { get; set; }
    public string Cidade { get; set; }
    public string Estado { get; set; }
}
```

### Registrar Serviço no DI

```csharp
// Program.cs
builder.Services.AddHttpClient<ICepService, CepService>(client =>
{
    client.BaseAddress = new Uri("https://viacep.com.br");
    client.Timeout = TimeSpan.FromSeconds(5);  // ← Timeout de 5s
    client.DefaultRequestHeaders.Add("User-Agent", "NexusEcommerce/1.0");
});

// Adicionar cache distribuído (Redis/MemoryCache)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
});
```

### Controller - Endpoint GET /api/cep

```csharp
// CepController.cs
[ApiController]
[Route("api/[controller]")]
public class CepController : ControllerBase
{
    private readonly ICepService _cepService;
    private readonly ILogger<CepController> _logger;

    public CepController(ICepService cepService, ILogger<CepController> logger)
    {
        _cepService = cepService;
        _logger = logger;
    }

    /// <summary>
    /// Busca endereço por CEP
    /// </summary>
    /// <param name="cep">CEP no formato 01310100 ou 01310-100</param>
    /// <returns>Endereço completo ou erro</returns>
    [HttpGet("{cep}")]
    [ProducesResponseType(typeof(EnderecoCompletado), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<EnderecoCompletado>> GetByCepAsync(string cep)
    {
        if (string.IsNullOrWhiteSpace(cep))
            return BadRequest(new { mensagem = "CEP é obrigatório" });

        try
        {
            var endereco = await _cepService.GetByCepAsync(cep);
            return Ok(endereco);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning("Validação falhou: {Mensagem}", ex.Message);
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (NotFoundException ex)
        {
            _logger.LogInformation("CEP não encontrado: {Cep}", cep);
            return NotFound(new { mensagem = $"CEP não encontrado: {cep}" });
        }
        catch (ExternalApiException ex)
        {
            _logger.LogError(ex, "API de CEP indisponível");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { mensagem = "Serviço de CEP temporariamente indisponível" }
            );
        }
    }
}
```

### Integração em POST Endereco

```csharp
// ClienteService.cs - Modificar método de criar endereco
public async Task<EnderecoResponse> CriarEnderecoAsync(Guid clienteId, CriarEnderecoRequest request)
{
    // 1️⃣ Validar cliente existe
    var cliente = await _clienteRepository.GetByIdAsync(clienteId);
    if (cliente == null)
        throw new NotFoundException("Cliente", clienteId);

    // 2️⃣ NOVO: Se CEP foi informado, buscar dados completos
    if (!string.IsNullOrWhiteSpace(request.Cep))
    {
        try
        {
            var enderecoCompletado = await _cepService.GetByCepAsync(request.Cep);

            // Preencher campos do endereço com dados da API
            request.Rua = enderecoCompletado.Rua;
            request.Bairro = enderecoCompletado.Bairro;
            request.Cidade = enderecoCompletado.Cidade;
            request.Estado = enderecoCompletado.Estado;
        }
        catch (NotFoundException)
        {
            throw new ValidationException($"CEP inválido ou não encontrado: {request.Cep}");
        }
        catch (ExternalApiException)
        {
            // Log do erro mas continua sem dados da API
            _logger.LogWarning("API de CEP indisponível, usando dados manuais");
        }
    }

    // 3️⃣ Criar endereço
    var endereco = Endereco.Criar(
        clienteId,
        request.Rua,
        request.Numero,
        request.Complemento,
        request.Bairro,
        request.Cidade,
        request.Estado,
        request.Cep,
        request.Tipo
    );

    // 4️⃣ Salvar
    await _enderecoRepository.AddAsync(endereco);
    await _enderecoRepository.SaveChangesAsync();

    return new EnderecoResponse
    {
        Id = endereco.EnderecoId,
        Rua = endereco.Rua,
        Numero = endereco.Numero,
        Complemento = endereco.Complemento,
        Bairro = endereco.Bairro,
        Cidade = endereco.Cidade,
        Estado = endereco.Estado,
        Cep = endereco.Cep,
        Tipo = endereco.Tipo.ToString(),
        Ativo = endereco.Ativo,
        DataCriacao = endereco.DataCriacao
    };
}
```

---

## ✅ Resultado Esperado

### 1️⃣ GET /api/cep/{cep} - CEP Válido

```bash
curl -X GET "http://localhost:5000/api/cep/01310100" \
  -H "Content-Type: application/json"
```

Response 200:

```json
{
  "cep": "01310-100",
  "rua": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP"
}
```

### 2️⃣ GET /api/cep/{cep} - CEP Inválido

```bash
curl -X GET "http://localhost:5000/api/cep/00000000"
```

Response 404:

```json
{
  "mensagem": "CEP não encontrado: 00000000",
  "timestamp": "2025-01-21T16:45:00Z",
  "status": 404
}
```

### 3️⃣ GET /api/cep/{cep} - Validação Falha

```bash
curl -X GET "http://localhost:5000/api/cep/1234"
```

Response 400:

```json
{
  "mensagem": "CEP deve ter 8 dígitos",
  "timestamp": "2025-01-21T16:45:00Z",
  "status": 400
}
```

### 4️⃣ POST /api/clientes/{clienteId}/enderecos - Com CEP

```bash
curl -X POST "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "01310100",
    "numero": "1000",
    "complemento": "Sala 500",
    "tipo": "Comercial"
  }'
```

Response 201:

```json
{
  "id": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
  "rua": "Avenida Paulista",
  "numero": "1000",
  "complemento": "Sala 500",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "cep": "01310-100",
  "tipo": "Comercial",
  "ativo": true,
  "dataCriacao": "2025-01-21T16:45:00Z"
}
```

---

## 📝 Arquivos Completos

### 1. CepService.cs (Completo)

```csharp
using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using NexusEcommerce.Application.Exceptions;

namespace NexusEcommerce.Application.Services
{
    /// <summary>
    /// Serviço para integração com API de CEP (ViaCEP)
    /// Responsável por buscar, validar e cachear dados de endereço
    /// </summary>
    public interface ICepService
    {
        /// <summary>
        /// Busca dados de endereço por CEP
        /// </summary>
        Task<EnderecoCompletado> GetByCepAsync(string cep);
    }

    public class CepService : ICepService
    {
        private readonly HttpClient _httpClient;
        private readonly IDistributedCache _cache;
        private readonly ILogger<CepService> _logger;

        private const string CEP_CACHE_KEY_PREFIX = "cep_";
        private const int CEP_CACHE_HOURS = 24;
        private const int HTTP_TIMEOUT_SECONDS = 5;

        public CepService(
            HttpClient httpClient,
            IDistributedCache cache,
            ILogger<CepService> logger)
        {
            _httpClient = httpClient;
            _cache = cache;
            _logger = logger;
        }

        /// <summary>
        /// Busca endereço por CEP com cache
        /// </summary>
        public async Task<EnderecoCompletado> GetByCepAsync(string cep)
        {
            // 1️⃣ Validar entrada
            ValidarCep(cep);
            var cepLimpo = LimparCep(cep);

            // 2️⃣ Tentar obter do cache
            var enderecoEmCache = await ObterDoCache(cepLimpo);
            if (enderecoEmCache != null)
                return enderecoEmCache;

            // 3️⃣ Chamar API
            var enderecoApiResponse = await ConsultarApiCep(cepLimpo);

            // 4️⃣ Mapear resposta para DTO
            var enderecoCompletado = MapearCepResponse(enderecoApiResponse, cepLimpo);

            // 5️⃣ Cachear resultado
            await ArmazenarEmCache(cepLimpo, enderecoCompletado);

            _logger.LogInformation(
                "CEP consultado com sucesso: {Cep} → {Cidade}/{Estado}",
                cepLimpo,
                enderecoCompletado.Cidade,
                enderecoCompletado.Estado
            );

            return enderecoCompletado;
        }

        /// <summary>
        /// Valida formato do CEP
        /// </summary>
        private void ValidarCep(string cep)
        {
            if (string.IsNullOrWhiteSpace(cep))
                throw new ValidationException("CEP é obrigatório");

            var cepLimpo = LimparCep(cep);

            if (!Regex.IsMatch(cepLimpo, @"^\d{8}$"))
                throw new ValidationException(
                    "CEP deve ter 8 dígitos no formato: 01310100 ou 01310-100"
                );
        }

        /// <summary>
        /// Remove formatação do CEP
        /// </summary>
        private string LimparCep(string cep) =>
            cep.Replace("-", "").Replace(".", "").Trim();

        /// <summary>
        /// Tenta obter do cache
        /// </summary>
        private async Task<EnderecoCompletado> ObterDoCache(string cepLimpo)
        {
            try
            {
                var cacheKey = $"{CEP_CACHE_KEY_PREFIX}{cepLimpo}";
                var cached = await _cache.GetStringAsync(cacheKey);

                if (cached != null)
                {
                    _logger.LogInformation("CEP encontrado em cache: {Cep}", cepLimpo);
                    return JsonSerializer.Deserialize<EnderecoCompletado>(cached);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro ao obter do cache: {Cep}", cepLimpo);
                // Continuar sem cache se falhar
            }

            return null;
        }

        /// <summary>
        /// Consulta API externa de CEP
        /// </summary>
        private async Task<CepResponse> ConsultarApiCep(string cepLimpo)
        {
            try
            {
                var url = $"/ws/{cepLimpo}/json/";

                using var cts = new CancellationTokenSource(
                    TimeSpan.FromSeconds(HTTP_TIMEOUT_SECONDS)
                );

                var response = await _httpClient.GetAsync(url, cts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "API retornou status {StatusCode} para CEP: {Cep}",
                        response.StatusCode,
                        cepLimpo
                    );
                    throw new ExternalApiException("API de CEP retornou erro");
                }

                var json = await response.Content.ReadAsStringAsync();
                var cepResponse = JsonSerializer.Deserialize<CepResponse>(json);

                if (cepResponse?.Erro == true)
                {
                    _logger.LogWarning("CEP não encontrado na API: {Cep}", cepLimpo);
                    throw new NotFoundException("CEP", cepLimpo);
                }

                return cepResponse;
            }
            catch (OperationCanceledException)
            {
                _logger.LogError("Timeout ao chamar API de CEP: {Cep}", cepLimpo);
                throw new ExternalApiException("API de CEP - Timeout");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erro de rede ao chamar API de CEP: {Cep}", cepLimpo);
                throw new ExternalApiException("API de CEP - Indisponível", ex);
            }
        }

        /// <summary>
        /// Mapeia resposta da API para DTO
        /// </summary>
        private EnderecoCompletado MapearCepResponse(CepResponse response, string cepLimpo)
        {
            var cepFormatado = $"{cepLimpo[..5]}-{cepLimpo[5..]}";

            return new EnderecoCompletado
            {
                Cep = cepFormatado,
                Rua = response.Logradouro ?? "",
                Bairro = response.Bairro ?? "",
                Cidade = response.Localidade ?? "",
                Estado = response.Uf ?? ""
            };
        }

        /// <summary>
        /// Armazena resultado em cache
        /// </summary>
        private async Task ArmazenarEmCache(string cepLimpo, EnderecoCompletado endereco)
        {
            try
            {
                var cacheKey = $"{CEP_CACHE_KEY_PREFIX}{cepLimpo}";
                var json = JsonSerializer.Serialize(endereco);

                await _cache.SetStringAsync(
                    cacheKey,
                    json,
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = 
                            TimeSpan.FromHours(CEP_CACHE_HOURS)
                    }
                );

                _logger.LogDebug("CEP armazenado em cache: {Cep}", cepLimpo);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro ao armazenar em cache: {Cep}", cepLimpo);
                // Não falhar se cache falhar
            }
        }
    }

    /// <summary>
    /// Response da API ViaCEP
    /// </summary>
    public class CepResponse
    {
        [JsonPropertyName("cep")]
        public string Cep { get; set; }

        [JsonPropertyName("logradouro")]
        public string Logradouro { get; set; }

        [JsonPropertyName("complemento")]
        public string Complemento { get; set; }

        [JsonPropertyName("bairro")]
        public string Bairro { get; set; }

        [JsonPropertyName("localidade")]
        public string Localidade { get; set; }

        [JsonPropertyName("uf")]
        public string Uf { get; set; }

        [JsonPropertyName("ibge")]
        public string Ibge { get; set; }

        [JsonPropertyName("gia")]
        public string Gia { get; set; }

        [JsonPropertyName("ddd")]
        public string Ddd { get; set; }

        [JsonPropertyName("siafi")]
        public string Siafi { get; set; }

        [JsonPropertyName("erro")]
        public bool Erro { get; set; }
    }

    /// <summary>
    /// DTO: Endereço completo após consulta CEP
    /// </summary>
    public class EnderecoCompletado
    {
        public string Cep { get; set; }
        public string Rua { get; set; }
        public string Bairro { get; set; }
        public string Cidade { get; set; }
        public string Estado { get; set; }
    }
}
```

### 2. CepController.cs (Completo)

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NexusEcommerce.Application.Exceptions;
using NexusEcommerce.Application.Services;

namespace NexusEcommerce.Api.Controllers
{
    /// <summary>
    /// Controller para busca de CEP e endereços
    /// Integração com API externa de CEP (ViaCEP)
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class CepController : ControllerBase
    {
        private readonly ICepService _cepService;
        private readonly ILogger<CepController> _logger;

        public CepController(
            ICepService cepService,
            ILogger<CepController> logger)
        {
            _cepService = cepService;
            _logger = logger;
        }

        /// <summary>
        /// Busca dados de endereço por CEP
        /// </summary>
        /// <param name="cep">CEP no formato 01310100 ou 01310-100</param>
        /// <returns>Endereço completo ou erro</returns>
        /// <response code="200">Endereço encontrado com sucesso</response>
        /// <response code="400">CEP inválido ou mal formatado</response>
        /// <response code="404">CEP não encontrado</response>
        /// <response code="503">API de CEP temporariamente indisponível</response>
        [HttpGet("{cep}")]
        [ProducesResponseType(typeof(EnderecoCompletado), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<EnderecoCompletado>> GetByCepAsync(string cep)
        {
            if (string.IsNullOrWhiteSpace(cep))
            {
                _logger.LogWarning("Requisição com CEP vazio");
                return BadRequest(new
                {
                    mensagem = "CEP é obrigatório",
                    timestamp = DateTime.UtcNow,
                    status = 400
                });
            }

            try
            {
                _logger.LogInformation("Consultando CEP: {Cep}", cep);
                var endereco = await _cepService.GetByCepAsync(cep);

                return Ok(endereco);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning("Validação falhou para CEP {Cep}: {Mensagem}", cep, ex.Message);
                return BadRequest(new
                {
                    mensagem = ex.Message,
                    timestamp = DateTime.UtcNow,
                    status = 400
                });
            }
            catch (NotFoundException ex)
            {
                _logger.LogInformation("CEP não encontrado: {Cep}", cep);
                return NotFound(new
                {
                    mensagem = $"CEP não encontrado: {cep}",
                    timestamp = DateTime.UtcNow,
                    status = 404
                });
            }
            catch (ExternalApiException ex)
            {
                _logger.LogError(ex, "API de CEP indisponível");
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        mensagem = "Serviço de CEP temporariamente indisponível",
                        timestamp = DateTime.UtcNow,
                        status = 503
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro inesperado ao consultar CEP: {Cep}", cep);
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensagem = "Erro ao processar requisição",
                        timestamp = DateTime.UtcNow,
                        status = 500
                    }
                );
            }
        }
    }

    /// <summary>
    /// DTO de resposta de erro
    /// </summary>
    public class ErrorResponse
    {
        public string Mensagem { get; set; }
        public DateTime Timestamp { get; set; }
        public int Status { get; set; }
    }
}
```

### 3. Program.cs - Modificação para Registrar CepService

```csharp
// Adicionar ao Program.cs

// ✅ NOVO: Registrar HttpClient com timeout para API CEP
builder.Services.AddHttpClient<ICepService, CepService>(client =>
{
    client.BaseAddress = new Uri("https://viacep.com.br");
    client.Timeout = TimeSpan.FromSeconds(5);
    client.DefaultRequestHeaders.Add("User-Agent", "NexusEcommerce/1.0");
})
.ConfigureHttpMessageHandlerBuilder(handler =>
{
    // Opcional: adicionar politicas de retry com Polly
    // handler.PrimaryHandler = new SocketsHttpHandler { ... };
});

// ✅ NOVO: Cache distribuído (Redis ou Memory)
if (builder.Configuration.GetValue<bool>("Cache:UseRedis"))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        var connectionString = builder.Configuration.GetConnectionString("Redis");
        options.Configuration = connectionString;
    });
}
else
{
    // Fallback para MemoryCache
    builder.Services.AddMemoryCache();
    builder.Services.Decorate<IDistributedCache, MemoryDistributedCache>();
}
```

---

## 📋 Testes com Scalar

### Testar GET /api/cep/{cep}

1. **Abrir Scalar:** <http://localhost:5000/scalar/v1>
2. **Buscar CEP Válido:**
   - Endpoint: GET /api/cep/01310100
   - Response: 200 OK com endereço
3. **Buscar CEP Inválido:**
   - Endpoint: GET /api/cep/00000000
   - Response: 404 Not Found
4. **CEP com Formatação:**
   - Endpoint: GET /api/cep/01310-100
   - Response: 200 OK (mesmo resultado)

---

## 📋 SQL para Verificação

```sql
-- Verificar endereços criados com CEP
SELECT 
    EnderecoId,
    ClienteId,
    Rua,
    Numero,
    Bairro,
    Cidade,
    Estado,
    Cep,
    Tipo,
    Ativo,
    DataCriacao
FROM Enderecos
WHERE Cep IS NOT NULL
ORDER BY DataCriacao DESC;

-- Contar endereços por cidade
SELECT 
    Cidade,
    COUNT(*) AS TotalEnderecos
FROM Enderecos
WHERE Cep IS NOT NULL
GROUP BY Cidade
ORDER BY TotalEnderecos DESC;
```

---

## 📋 Checklist de Implementação

- ✅ CepService.cs implementado com HTTPClient wrapper
- ✅ ICepService interface definida
- ✅ Validação de formato CEP
- ✅ Tratamento de erros da API
- ✅ Cache de resultados (24h TTL)
- ✅ Timeout configurado (5 segundos)
- ✅ Logging estruturado
- ✅ CepController.cs com endpoint GET
- ✅ Integração em POST Endereco (auto-complete)
- ✅ Tipos de exceção customizados
- ✅ DTOs de request/response
- ✅ Documentação XML
- ✅ Swagger/OpenAPI atualizado

---

## 🧪 Teste Completo Passo-a-Passo

### 1️⃣ GET /api/cep (Busca de CEP)

```bash
# Cenário 1: CEP válido
curl -X GET "http://localhost:5000/api/cep/01310100"

# Cenário 2: CEP com formatação
curl -X GET "http://localhost:5000/api/cep/01310-100"

# Cenário 3: CEP inválido
curl -X GET "http://localhost:5000/api/cep/00000000"

# Cenário 4: CEP com tamanho errado
curl -X GET "http://localhost:5000/api/cep/1234"
```

### 2️⃣ POST /api/clientes/{id}/enderecos (Com Integração de CEP)

```bash
# Criar endereço informando apenas CEP
curl -X POST "http://localhost:5000/api/clientes/12345678-1234-1234-1234-123456789012/enderecos" \
  -H "Content-Type: application/json" \
  -d '{
    "cep": "01310100",
    "numero": "1000",
    "complemento": "Sala 500",
    "tipo": "Comercial"
  }'

# Resultado: Endereço criado com Rua, Bairro, Cidade, Estado preenchidos automaticamente!
```

---

## 🚀 Otimizações Implementadas

| Otimização | Benefício | Implementação |
|-----------|----------|----------------|
| **Cache 24h** | Evita repetir chamadas | Redis/MemoryCache |
| **Timeout 5s** | Evita hanging requests | CancellationToken |
| **Validação** | Falha rápido | Regex + throw early |
| **Logging** | Rastreamento | ILogger estruturado |
| **Error Handling** | Resiliência | Try-catch + custom exceptions |
| **Formatação** | Sanitização | Remove "-" e "." |

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18: GET /api/clientes/{id}
✅ PASSO 19: GET /api/clientes/email/{email}
✅ PASSO 20: GET /api/clientes (com paging)
✅ PASSO 21: GET /api/clientes (com filtros)
✅ PASSO 22: Validações + Exception Handling
✅ PASSO 23: POST /api/clientes
✅ PASSO 24: PUT /api/clientes/{id}
✅ PASSO 25: DELETE /api/clientes/{id}
✅ PASSO 26: Endpoints Endereco (1:N)
✅ PASSO 27: Endpoints Avançados (Dashboard)
✅ PASSO 28: Database + Migrations
✅ PASSO 29: GET /api/cep/{cep} (ESTE PASSO)

TOTAL: 12 endpoints principais + subnúmeros de Endereco
```

---

## 💡 Próximas Implementações (Fora deste escopo)

```text
1. Circuit Breaker com Polly
   - Falhar rápido se API indisponível
   - Evitar cascata de erros

2. Rate Limiting
   - Limitar requisições por IP
   - Proteger contra abuso

3. Autenticação JWT
   - Proteger endpoints
   - Claims-based authorization

4. Validações com FluentValidation
   - Rules complexas
   - Custom validators

5. Background Jobs
   - Atualizar cache offline
   - Sincronizar dados
```

---

## 🔗 Próximas Fases

Após completar AULA 02 (29/29):

```text
AULA 03: Segurança & Autenticação
├─ JWT tokens
├─ Claims-based authorization
└─ Password hashing (BCrypt)

AULA 04: Testes & Qualidade
├─ Testes unitários (xUnit)
├─ Testes de integração
└─ Mocks (Moq)

AULA 05: Deployment & DevOps
├─ Docker
├─ Kubernetes
└─ CI/CD (GitHub Actions)
```

---

## 📋 Checklist Final - AULA 02 Completa

- ✅ BLOCO 1: Enums, Value Objects, Entities (PASSOS 01-05)
- ✅ BLOCO 2: EF Core, DbContext, Repositories (PASSOS 07-13)
- ✅ BLOCO 3: DTOs para Transferência de Dados (PASSOS 14-17)
- ✅ BLOCO 4: Endpoints GET com Filtros (PASSOS 18-22)
- ✅ BLOCO 5: CRUD Completo + Avançado (PASSOS 23-27)
- ✅ BLOCO 6: Database Setup + Integração Externa (PASSOS 28-29)

---

## 🎯 Conclusão

Você completou com sucesso:

```text
✅ BLOCO 1: 5/5 PASSOS ✅
✅ BLOCO 2: 7/7 PASSOS ✅
✅ BLOCO 3: 4/4 PASSOS ✅
✅ BLOCO 4: 5/5 PASSOS ✅
✅ BLOCO 5: 5/5 PASSOS ✅
✅ BLOCO 6: 2/2 PASSOS ✅

TOTAL: 29/29 PASSOS CONCLUÍDOS! 🎉

SISTEMA COMPLETO & 100% FUNCIONAL! 🚀
```

### Arquitetura Implementada

```text
┌─────────────────────────────────────────┐
│       ASP.NET Core 10 API               │
│  (Controllers, Endpoints, Routing)      │
└──────────────┬──────────────────────────┘
               │
┌──────────────▼──────────────────────────┐
│    Application Services Layer           │
│  (ClienteService, CepService)           │
│  (Validation, Business Logic)           │
└──────────────┬──────────────────────────┘
               │
┌──────────────▼──────────────────────────┐
│   Infrastructure Layer                  │
│  (Repository Pattern, DbContext)        │
│  (External API Integration - ViaCEP)    │
└──────────────┬──────────────────────────┘
               │
┌──────────────▼──────────────────────────┐
│    Domain Layer (Core)                  │
│  (Entities, Value Objects, DTOs)        │
│  (Business Rules, Validation)           │
└──────────────┬──────────────────────────┘
               │
┌──────────────▼──────────────────────────┐
│    Data Layer                           │
│  (SQL Server, Migrations)               │
│  (Seed Data, Indexes)                   │
└─────────────────────────────────────────┘
```

---

**Desenvolvido com ❤️ por Prof. Cristiano de Paula** | Passo 29 de 29 | Status: ✅ PRONTO PARA PRODUÇÃO

AULA 02 (Documentação Completa): 29/29 PASSOS ✅ **COMPLETO!**

**🎉 PROJETO NEXUS ECOMMERCE - PROJETO BASE - 100% CONCLUÍDO! 🎉**

## Próximas Jornadas

1. **AULA 03:** Testes Unitários & Integração
2. **AULA 04:** Microserviços & Event-Driven
3. **AULA 05:** Performance & Optimization

**Parabéns! Você tem uma API de produção pronta para usar! 🚀**
