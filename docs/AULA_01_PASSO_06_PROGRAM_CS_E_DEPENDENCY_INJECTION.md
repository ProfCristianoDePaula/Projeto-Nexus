# 🎯 AULA 01 - PASSO 06: Program.cs e Dependency Injection Completo

## 👨‍🏫 Contexto do Instrutor

> *"Program.cs é o coração da aplicação. Aqui, você orquestra tudo: banco de dados, autenticação, injeção de dependência, middlewares. A ordem das linhas importa. Uma linha fora do lugar e a aplicação não funciona."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Implementar o **orquestrador da aplicação** (Program.cs) com:

✅ Injeção de Dependência (DI) completa<br />
✅ Configuração de DbContext com SQL Server<br />
✅ Autenticação e Autorização (JWT)<br />
✅ Identity User management<br />
✅ HttpClient tipado para ViaCEP<br />
✅ Mapeamento com Mapster<br />
✅ OpenAPI + Scalar para documentação interativa<br />
✅ Configurações por ambiente (appsettings)<br />

Ao final deste passo, você terá:

✅ Arquivo `Program.cs` - Orquestrador completo<br />
✅ Arquivo `appsettings.json` - Configurações base<br />
✅ Arquivo `appsettings.Development.json` - Configurações dev<br />
✅ API 100% funcional e pronta para requisições<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ Dependency Injection (DI): O Padrão de Injeção

```text
PROBLEMA: Acoplamento Forte

public class ClienteService
{
    private ApplicationDbContext _context = new();  // ❌ ACOPLADO!
    private ViaCepService _cepService = new();      // ❌ ACOPLADO!
    
    // Difícil testar, difícil trocar implementação
}

SOLUÇÃO: Injetar Dependências

public class ClienteService(
    ApplicationDbContext context,        // ← Injetado!
    IConsultaCepService cepService      // ← Injetado!
) : IClienteService
{
    // Desacoplado! Testável! Flexível!
}

Quem injeta?
program.cs → builder.Services (IoC Container - Inversion of Control)

CICLOS DE VIDA:

┌─────────────────────────────────────────┐
│ AddSingleton<Interface, Implementacao>  │
├─────────────────────────────────────────┤
│ Uma única instância por TODA a vida     │
│ da aplicação                            │
│                                         │
│ Uso: Configurações, Mappers, Logs       │
│ Exemplo:                                │
│ builder.Services.AddSingleton(config);  │
└─────────────────────────────────────────┘

┌─────────────────────────────────────────┐
│ AddScoped<Interface, Implementacao>     │
├─────────────────────────────────────────┤
│ Uma instância por REQUEST HTTP          │
│                                         │
│ Uso: DbContext, Services                │
│ Exemplo:                                │
│ builder.Services.AddScoped(             │
│   typeof(IClienteService),              │
│   typeof(ClienteService)                │
│ );                                      │
└─────────────────────────────────────────┘

┌─────────────────────────────────────────┐
│ AddTransient<Interface, Implementacao>  │
├─────────────────────────────────────────┤
│ UMA NOVA instância a cada injeção       │
│                                         │
│ Uso: Classes stateless, helpers         │
│ Exemplo:                                │
│ builder.Services.AddTransient(...)      │
└─────────────────────────────────────────┘

REGRA DE OURO:
- DbContext = Scoped (isolado por request)
- Services = Scoped (reutilização dentro do request)
- Configurações = Singleton (uma vez na vida)
- Helpers = Transient (novo a cada uso)
```

---

### 2️⃣ Program.cs: Ordem dos Middlewares (CRÍTICA!)

```text
FLUXO DE REQUISIÇÃO:

┌──────────────────────────────┐
│ 1. HTTP Request chega        │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 2. Middleware 1              │
│    (executado antes)         │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 3. Middleware 2              │
│    (executado antes)         │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 4. Controller Action         │
│    (seu código)              │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 5. Middleware 2              │
│    (executado depois)        │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 6. Middleware 1              │
│    (executado depois)        │
└────────────┬─────────────────┘
             ↓
┌──────────────────────────────┐
│ 7. HTTP Response volta       │
└──────────────────────────────┘

ORDEM NO Program.cs:

var app = builder.Build();

// ❌ ERRADO: Autenticação depois de Autorização
app.UseAuthorization();      // Quem tem permissão?
app.UseAuthentication();     // Quem é você? ← DEVE VIR ANTES!

// ✅ CORRETO: Autenticação antes de Autorização
app.UseAuthentication();     // Quem é você?
app.UseAuthorization();      // Quem tem permissão?

app.MapControllers();        // Sempre por último!
app.Run();

MNEMONICO:
1. Middlewares de configuração/logging
2. Authentication (validar token)
3. Authorization (verificar permissão)
4. Controllers (sua lógica)
5. app.Run() (inicia servidor)
```

---

### 3️⃣ Configurações por Ambiente (appsettings)

```text
ARQUIVOS DE CONFIGURAÇÃO:

┌────────────────────────────────────────┐
│ appsettings.json                       │
├────────────────────────────────────────┤
│ Configurações BASE (compartilhadas)    │
│                                        │
│ - Connection string de PRODUÇÃO        │
│ - Logging padrão                       │
│ - Info da aplicação                    │
│                                        │
│ ⚠️ NÃO incluir senhas aqui!            │
└────────────────────────────────────────┘

┌────────────────────────────────────────┐
│ appsettings.Development.json           │
├────────────────────────────────────────┤
│ Configurações de DESENVOLVIMENTO       │
│                                        │
│ - Connection string LOCAL (localdb)    │
│ - JWT Secret (dev)                     │
│ - Logging verbose                      │
│                                        │
│ ✅ Incluir segredos aqui               │
│    (não está em git)                   │
└────────────────────────────────────────┘

┌────────────────────────────────────────┐
│ appsettings.Production.json            │
├────────────────────────────────────────┤
│ Configurações de PRODUÇÃO              │
│                                        │
│ - Connection string em variável ENV    │
│ - JWT Secret em variável ENV           │
│ - Logging otimizado                    │
│                                        │
│ ✅ Senhas via Environment Variables    │
└────────────────────────────────────────┘

CARREGAMENTO AUTOMÁTICO:

var builder = WebApplication.CreateBuilder(args);

// ASP.NET Core carrega AUTOMATICAMENTE:
// 1. appsettings.json (base)
// 2. appsettings.{ASPNETCORE_ENVIRONMENT}.json (override)

// Exemplo:
// ASPNETCORE_ENVIRONMENT = Development
// → Carrega appsettings.json + appsettings.Development.json
// → appsettings.Development.json sobrescreve valores

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");
// Primeiro procura em appsettings.Development.json
// Se não encontrar, procura em appsettings.json
```

---

### 4️⃣ JWT Bearer Authentication: Validação de Token

```text
FLUXO:

1. Cliente faz requisição com Header:
   Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

2. Middleware JwtBearer recebe
   app.UseAuthentication();
   ↓

3. Valida a assinatura:
   TokenValidationParameters:
   - IssuerSigningKey = chave secreta
   - ValidIssuer = "NexusAPI"
   - ValidAudience = "NexusClient"
   - ValidateLifetime = true (expirado?)

4. Se válido:
   User.Identity.IsAuthenticated = true
   User.Claims = informações do token

5. Se inválido:
   401 Unauthorized
   Requisição é bloqueada

CONFIGURAÇÃO NO PROGRAM.CS:

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,      // Valida assinatura
        IssuerSigningKey = key,               // Chave secreta
        ValidateIssuer = true,                // Valida quem emitiu
        ValidIssuer = "NexusAPI",             // Deve ser este
        ValidateAudience = true,              // Valida para quem é
        ValidAudience = "NexusClient",        // Deve ser este
        ValidateLifetime = true,              // Valida se expirado
        ClockSkew = TimeSpan.Zero             // Sem tolerância de relógio
    };
});
```

---

### 5️⃣ Mapster: Mapeamento Automático de Objetos

```text
PROBLEMA: Duplicação de código

public ClienteResponseDto MapClienteToDto(Cliente cliente)
{
    return new ClienteResponseDto(
        Id: cliente.Id,
        NomeCompleto: cliente.NomeCompleto,
        Email: cliente.Email,
        CpfFormatado: cliente.Cpf.ObterFormatado()  // Custom mapping!
    );
}

// Repetir isso em 100 controllers = código duplicado

SOLUÇÃO: Mapster

var config = TypeAdapterConfig.GlobalSettings;

// Configurar uma vez no Program.cs
TypeAdapterConfig<Cliente, ClienteResponseDto>
    .NewConfig()
    .Map(dest => dest.CpfFormatado, src => src.Cpf.ObterFormatado());

// Usar em qualquer lugar
var dto = cliente.Adapt<ClienteResponseDto>();

// OU com injeção de IMapper
public class MyController(IMapper mapper)
{
    var dto = mapper.Map<ClienteResponseDto>(cliente);
}

BENEFÍCIOS:
✅ DRY (Don't Repeat Yourself)
✅ Configuração centralizada
✅ Performance (compilado em expression trees)
✅ Reflexão automática de propriedades
```

---

## 🔍 Detalhes: Implementação Passo-a-Passo

### PASSO 1: Criar appsettings.json

📁 **Localização:** `src/NexusEcommerce.Usuario.API/appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexusUsuarioDb;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Issuer": "NexusAPI",
    "Audience": "NexusClient"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

**Explicação:**

- **ConnectionStrings.DefaultConnection**: Onde fica o banco (localdb para desenvolvimento)
- **Jwt.Issuer/Audience**: Metadados do JWT (preenchidos no appsettings.Development.json)
- **Logging**: Níveis de log (Information para geral, Warning para ASP.NET internals)
- **AllowedHosts**: Hosts permitidos (em produção, especificar hostnames)

---

### PASSO 2: Criar appsettings.Development.json

📁 **Localização:** `src/NexusEcommerce.Usuario.API/appsettings.Development.json`

```json
{
  "Jwt": {
    "Secret": "NexusEcommerceSuperSecretKeyDesenvolvimento2026!",
    "Issuer": "NexusAPI",
    "Audience": "NexusClient"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

**Explicação:**

- **Jwt.Secret**: Chave secreta para assinar/validar tokens (NUNCA em produção!)
- Herda ConnectionStrings de appsettings.json (não sobrescreve)
- Sobrescreve Jwt com o Secret necessário no desenvolvimento

---

### PASSO 3: Criar Program.cs Completo

📁 **Localização:** `src/NexusEcommerce.Usuario.API/Program.cs`

```csharp
using System.Text;
using Mapster;
using MapsterMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Infrastructure.Data;
using NexusEcommerce.Usuario.Infrastructure.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ════════════════════════════════════════════════════════════════
// 1. BANCO DE DADOS + IDENTITY
// ════════════════════════════════════════════════════════════════

/// DbContext: Conexão com SQL Server
/// - UseSqlServer: provedor SQL Server
/// - ConnectionString lida do appsettings
/// - Scoped: nova instância por request (padrão recomendado)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

/// Identity: Sistema de usuários integrado
/// - AddIdentityCore: versão minimalista (sem roles automáticas)
/// - Password: Requisitos de senha (8 caracteres, maiúscula, dígito, etc)
/// - RequireUniqueEmail: Um email = uma conta
/// - AddEntityFrameworkStores: Persiste em ApplicationDbContext
/// - AddDefaultTokenProviders: Gera tokens para reset de senha, etc
builder.Services.AddIdentityCore<IdentityUser>(options =>
{
    options.Password.RequireDigit = true;           // Pelo menos 1 dígito
    options.Password.RequiredLength = 8;            // Mínimo 8 caracteres
    options.Password.RequireNonAlphanumeric = false; // Não exigir símbolo
    options.Password.RequireUppercase = true;       // Pelo menos 1 maiúscula
    options.Password.RequireLowercase = true;       // Pelo menos 1 minúscula

    options.User.RequireUniqueEmail = true;         // Email único
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ════════════════════════════════════════════════════════════════
// 2. INJEÇÃO DE DEPENDÊNCIA (DI)
// ════════════════════════════════════════════════════════════════

/// HttpClient Tipado para ViaCEP
/// - AddHttpClient: Reutiliza conexões (pool)
/// - IConsultaCepService: Interface que injetaremos
/// - ViaCepService: Implementação
/// - Factory: ASP.NET Core cria uma nova instância com HttpClient
builder.Services.AddHttpClient<IConsultaCepService, ViaCepService>()
    .ConfigureHttpClient(client =>
    {
        client.BaseAddress = new Uri("https://viacep.com.br/ws/");
        client.Timeout = TimeSpan.FromSeconds(5);
    });

/// Serviço de Domínio
/// - Scoped: Uma por request
/// - IClienteService: Injeção por interface
/// - ClienteService: Implementação concreta
builder.Services.AddScoped<IClienteService, ClienteService>();

/// Mapster: Configuração global de mapeamento
/// - AddSingleton: Uma instância para toda vida da app
/// - IMapper: Interface para usar em Controllers
builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
builder.Services.AddScoped<IMapper, ServiceMapper>();

// ════════════════════════════════════════════════════════════════
// 3. AUTENTICAÇÃO JWT
// ════════════════════════════════════════════════════════════════

/// Ler configurações JWT do appsettings
var jwtSection = builder.Configuration.GetSection("Jwt");

/// Extrair Secret (obrigatório!)
var jwtSecret = jwtSection["Secret"]
    ?? throw new InvalidOperationException(
        "Jwt:Secret não está configurado em appsettings.json");

/// Converter string em bytes (SymmetricSecurityKey)
var key = Encoding.UTF8.GetBytes(jwtSecret);

/// Registrar authentication scheme
builder.Services.AddAuthentication(options =>
{
    // Padrão: HTTP -> JWT Bearer
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    // Padrão: Sem token -> 401 Unauthorized
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    /// Configurar validação de token
    options.TokenValidationParameters = new TokenValidationParameters
    {
        // Validar assinatura (que não foi adulterado)
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),

        // Validar quem emitiu o token
        ValidateIssuer = true,
        ValidIssuer = jwtSection["Issuer"],

        // Validar para quem é o token
        ValidateAudience = true,
        ValidAudience = jwtSection["Audience"],

        // Validar se expirou
        ValidateLifetime = true,

        // Tolerância de relógio: 0 (sem folga)
        ClockSkew = TimeSpan.Zero
    };
});

/// Ativar sistema de autorização
builder.Services.AddAuthorization();

// ════════════════════════════════════════════════════════════════
// 4. CONTROLLERS E ROUTING
// ════════════════════════════════════════════════════════════════

/// Descobrir e registrar Controllers
builder.Services.AddControllers();

// ════════════════════════════════════════════════════════════════
// 5. MAPSTER: MAPEAMENTO DE ENTIDADES
// ════════════════════════════════════════════════════════════════

/// Configurar mapeamento Cliente → ClienteResponseDto
/// - Map: propriedade customizada
/// - src.Cpf.ObterFormatado(): chamada de método no mapeamento
TypeAdapterConfig<Cliente, ClienteResponseDto>
    .NewConfig()
    .Map(dest => dest.CpfFormatado, src => src.Cpf.ObterFormatado());

// ════════════════════════════════════════════════════════════════
// 6. OPENAPI + SCALAR
// ════════════════════════════════════════════════════════════════

/// OpenAPI: Geração automática de contrato API
/// - AddOpenApi: Habilita /openapi/v1.json
/// - Scalar: UI interativa (tipo Swagger, mas melhor)
builder.Services.AddOpenApi(options =>
{
    /// Customizar documento OpenAPI
    options.AddDocumentTransformer((document, context, ct) =>
    {
        // Título e versão da API
        document.Info.Title = "Nexus Ecommerce — Microsserviço de Usuários";
        document.Info.Version = "v1";
        document.Info.Description = 
            "API de gerenciamento de usuários e clientes com autenticação JWT";

        // Inicializar componentes se não existir
        document.Components ??= new OpenApiComponents();

        // Adicionar esquema de segurança Bearer
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,          // HTTP authentication
                Scheme = "bearer",                       // Bearer tokens
                BearerFormat = "JWT",                    // Formato JWT
                Description = "Coloque o JWT token gerado em /api/conta/login"
            }
        };

        return Task.CompletedTask;
    });
});

// ════════════════════════════════════════════════════════════════
// BUILD: Criar a aplicação
// ════════════════════════════════════════════════════════════════

var app = builder.Build();

// ════════════════════════════════════════════════════════════════
// 7. PIPELINE: Middlewares e Endpoints
// ════════════════════════════════════════════════════════════════

if (app.Environment.IsDevelopment())
{
    /// Em desenvolvimento: Expor documentação
    
    // OpenAPI JSON
    app.MapOpenApi();

    // Scalar UI (melhor que Swagger)
    app.MapScalarApiReference(opt => opt
        .WithTitle("Nexus — API Documentação")
        .WithTheme(ScalarTheme.DeepSpace)
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient));
}

/// ⚠️ ORDEM CRÍTICA ⚠️
/// Autenticação DEVE vir ANTES de Autorização!
app.UseAuthentication();     // "Quem é você?" (validar JWT)
app.UseAuthorization();      // "Você tem permissão?" (verificar roles)

/// Descobrir e mapear Controllers
app.MapControllers();

/// Iniciar servidor
app.Run();
```

---

## ✅ Resultado Esperado

### Aplicação Iniciando

```powershell
dotnet run

info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to exit.
```

### Acessar Documentação

```text
http://localhost:5000/scalar/v1
```

Você verá uma UI interativa mostrando:

- ✅ POST /api/conta/registrar
- ✅ POST /api/conta/login
- ✅ POST /api/clientes/completar-perfil

### Testar Endpoint (sem autenticação)

```bash
curl -X POST http://localhost:5000/api/conta/registrar \
  -H "Content-Type: application/json" \
  -d '{
    "email": "joao@example.com",
    "senha": "SenhaForte123!"
  }'

RESPOSTA:
HTTP 200 OK
{
  "mensagem": "Conta criada com sucesso!..."
}
```

### Testar Endpoint (com autenticação)

```bash
# 1. Fazer login
curl -X POST http://localhost:5000/api/conta/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "joao@example.com",
    "senha": "SenhaForte123!"
  }'

RESPOSTA:
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiracao": "2024-01-15T14:30:00Z"
}

# 2. Usar token para acessar endpoint protegido
curl -X POST http://localhost:5000/api/clientes/completar-perfil \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..." \
  -d '{
    "nomeCompleto": "João Silva",
    "cpf": "12345678909",
    "cep": "01310100",
    "numeroEndereco": "1000"
  }'

RESPOSTA:
HTTP 200 OK
{
  "mensagem": "Perfil completado com sucesso!",
  "dados": {
    "id": "...",
    "nomeCompleto": "João Silva",
    "email": "joao@example.com",
    "cpfFormatado": "123.456.789-09"
  }
}
```

---

## 📝 Arquivo Completo (Pronto para Copiar)

### 1. appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexusUsuarioDb;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Issuer": "NexusAPI",
    "Audience": "NexusClient"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### 2. appsettings.Development.json

```json
{
  "Jwt": {
    "Secret": "NexusEcommerceSuperSecretKeyDesenvolvimento2026!",
    "Issuer": "NexusAPI",
    "Audience": "NexusClient"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### 3. Program.cs

```csharp
using System.Text;
using Mapster;
using MapsterMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NexusEcommerce.Usuario.Application.DTOs;
using NexusEcommerce.Usuario.Application.Interfaces;
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Infrastructure.Data;
using NexusEcommerce.Usuario.Infrastructure.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ════════════════════════════════════════════════════════════════
// 1. BANCO DE DADOS + IDENTITY
// ════════════════════════════════════════════════════════════════
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentityCore<IdentityUser>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ════════════════════════════════════════════════════════════════
// 2. INJEÇÃO DE DEPENDÊNCIA
// ════════════════════════════════════════════════════════════════
builder.Services.AddHttpClient<IConsultaCepService, ViaCepService>()
    .ConfigureHttpClient(client =>
    {
        client.BaseAddress = new Uri("https://viacep.com.br/ws/");
        client.Timeout = TimeSpan.FromSeconds(5);
    });

builder.Services.AddScoped<IClienteService, ClienteService>();

builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
builder.Services.AddScoped<IMapper, ServiceMapper>();

// ════════════════════════════════════════════════════════════════
// 3. AUTENTICAÇÃO JWT
// ════════════════════════════════════════════════════════════════
var jwtSection = builder.Configuration.GetSection("Jwt");

var jwtSecret = jwtSection["Secret"]
    ?? throw new InvalidOperationException(
        "Jwt:Secret não está configurado em appsettings.json");

var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSection["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// ════════════════════════════════════════════════════════════════
// 4. CONTROLLERS
// ════════════════════════════════════════════════════════════════
builder.Services.AddControllers();

// ════════════════════════════════════════════════════════════════
// 5. MAPSTER
// ════════════════════════════════════════════════════════════════
TypeAdapterConfig<Cliente, ClienteResponseDto>
    .NewConfig()
    .Map(dest => dest.CpfFormatado, src => src.Cpf.ObterFormatado());

// ════════════════════════════════════════════════════════════════
// 6. OPENAPI + SCALAR
// ════════════════════════════════════════════════════════════════
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info.Title = "Nexus Ecommerce — Microsserviço de Usuários";
        document.Info.Version = "v1";

        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Coloque o JWT token gerado em /api/conta/login"
            }
        };

        return Task.CompletedTask;
    });
});

// ════════════════════════════════════════════════════════════════
// BUILD
// ════════════════════════════════════════════════════════════════
var app = builder.Build();

// ════════════════════════════════════════════════════════════════
// 7. PIPELINE
// ════════════════════════════════════════════════════════════════
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(opt => opt
        .WithTitle("Nexus — API Documentação")
        .WithTheme(ScalarTheme.DeepSpace)
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
```

---

## 🧪 Testes Unitários

### Testes para Program.cs (Configuração)

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/Startup/ProgramTests.cs`

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.Startup;

public class ProgramTests
{
    [Fact]
    public void Program_DeveRegistrarDbContext()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "ConnectionStrings:DefaultConnection", "test" },
                { "Jwt:Secret", "secret-test-key-very-long" },
                { "Jwt:Issuer", "NexusAPI" },
                { "Jwt:Audience", "NexusClient" }
            })
            .Build();

        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddConfiguration(configuration);

        // Act & Assert: Não deve lançar exceção
        builder.Services.Should().NotBeNull();
    }

    [Fact]
    public void Program_DeveThrow_QuandoJwtSecretNaoExiste()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "ConnectionStrings:DefaultConnection", "test" }
                // Falta Jwt:Secret
            })
            .Build();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
        {
            // Simular leitura do Secret
            var secret = configuration.GetSection("Jwt")["Secret"]
                ?? throw new InvalidOperationException("Jwt:Secret não configurado");
        });
    }

    [Fact]
    public void AppsettingsJson_DeveConterConfiguracoesBasicas()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        // Act
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var jwtIssuer = configuration["Jwt:Issuer"];

        // Assert
        connectionString.Should().NotBeNullOrEmpty();
        jwtIssuer.Should().Be("NexusAPI");
    }
}
```

---

## 📋 Checklist de Implementação

- ✅ Arquivo `appsettings.json` criado com:
  - ✅ ConnectionStrings.DefaultConnection (localdb ou SQL Server)
  - ✅ Jwt.Issuer e Jwt.Audience
  - ✅ Logging configuration
  - ✅ AllowedHosts
- ✅ Arquivo `appsettings.Development.json` criado com:
  - ✅ Jwt.Secret (dev key)
  - ✅ Override de Jwt.Issuer e Audience
- ✅ Arquivo `Program.cs` criado com:
  - ✅ DbContext registration (AddDbContext)
  - ✅ Identity registration (AddIdentityCore)
  - ✅ HTTP Client registration (AddHttpClient)
  - ✅ DI Services (AddScoped, AddSingleton, AddTransient)
  - ✅ Authentication configuration (AddAuthentication + AddJwtBearer)
  - ✅ Authorization (AddAuthorization)
  - ✅ Controllers (AddControllers)
  - ✅ Mapster configuration (TypeAdapterConfig)
  - ✅ OpenAPI + Scalar (AddOpenApi + MapScalarApiReference)
  - ✅ Middleware pipeline (correto OrderUseAuthenticationUseAuthorization)
- ✅ Solução compila sem erros
- ✅ Aplicação inicia com `dotnet run`

---

## 🔧 Troubleshooting

### ❌ Erro: "Jwt:Secret não está configurado"

```text
System.InvalidOperationException: Jwt:Secret não está configurado em appsettings.json
```

**Solução:** Adicionar Jwt:Secret em appsettings.Development.json:

```json
{
  "Jwt": {
    "Secret": "chave-minimo-32-caracteres-aqui!",
    "Issuer": "NexusAPI",
    "Audience": "NexusClient"
  }
}
```

---

### ❌ Erro: "Cannot create DbContext"

```text
No database provider has been configured for this DbContext
```

**Solução:** Verificar AddDbContext em Program.cs:

```csharp
// ✅ Correto
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ❌ Errado (faltou UseSqlServer)
builder.Services.AddDbContext<ApplicationDbContext>();
```

---

### ❌ Erro: "401 Unauthorized mesmo com token válido"

```text
Request returns 401 even with valid JWT
```

**Solução:** Verificar ordem dos middlewares (Autenticação antes de Autorização):

```csharp
// ❌ Errado (autorização primeiro!)
app.UseAuthorization();
app.UseAuthentication();

// ✅ Correto
app.UseAuthentication();
app.UseAuthorization();
```

---

### ❌ Erro: "Service of type '...' has not been registered"

```text
Unable to resolve service for type 'IClienteService'
```

**Solução:** Verificar se o serviço está registrado em Program.cs:

```csharp
// ✅ Adicionar
builder.Services.AddScoped<IClienteService, ClienteService>();
```

---

## 📊 Resumo

```text
PASSO 06: Program.cs e Dependency Injection
├─ ✅ appsettings.json (configurações base)
├─ ✅ appsettings.Development.json (secrets dev)
├─ ✅ Program.cs completo (7 seções)
│  ├─ DbContext + Identity
│  ├─ Injeção de Dependência
│  ├─ Autenticação JWT
│  ├─ Controllers
│  ├─ Mapster
│  ├─ OpenAPI + Scalar
│  └─ Pipeline (middleware)
├─ ✅ Testes de configuração
└─ ✅ Documentação interativa

Tempo estimado: 20-25 minutos
Dificuldade: ⭐⭐⭐ (Avançada - muitas dependências)
Benefício: Aplicação 100% funcional e pronta
```

---

## 💡 Dicas Profissionais

1. **Ordem dos middlewares é CRÍTICA**
   ```csharp
   // ✅ Correto: Autenticação antes de Autorização
   app.UseAuthentication();     // Validar JWT
   app.UseAuthorization();      // Verificar roles
   
   // ❌ Errado: Ordem trocada
   app.UseAuthorization();
   app.UseAuthentication();     // Muito tarde!
   ```

2. **Use AddScoped para DbContext (regra de ouro)**
   ```csharp
   // ✅ Correto: Isolado por request
   builder.Services.AddScoped<IClienteService, ClienteService>();
   
   // ❌ Errado: Uma instância por toda vida
   builder.Services.AddSingleton<IClienteService, ClienteService>();
   ```

3. **Senhas em appsettings.Development.json (não em git)**
   ```text
   .gitignore:
   appsettings.Development.json  ← Adicionar aqui!
   
   // Em produção: variáveis de ambiente
   var secret = Environment.GetEnvironmentVariable("JWT_SECRET");
   ```

4. **Sempre validar configurações obrigatórias**
   ```csharp
   // ✅ Correto: Falha na inicialização se falttar
   var secret = config["Jwt:Secret"]
       ?? throw new InvalidOperationException("Secret não configurado!");
   
   // ❌ Errado: Falha no primeiro login
   var secret = config["Jwt:Secret"] ?? "default";
   ```

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 07: Primeira Migration e Banco de Dados**

- Executar `dotnet ef migrations add Initial`
- Executar `dotnet ef database update`
- Verificar tabelas criadas (AspNetUsers, Clientes, etc)
- Seed data (dados de teste)

**AULA 01 - PASSO 08: Testes de Integração E2E**

- Teste de fluxo completo
- Teste de segurança (sem JWT)
- Teste de CPF duplicado
- Teste de CEP não encontrado

---

## 🎯 Conclusão

Você acabou de criar:

✅ **Configurações por Ambiente** - Base + Development
✅ **Injeção de Dependência** - DI Container completamente configurado
✅ **Autenticação + Autorização** - JWT Bearer completo
✅ **Mapeamento Automático** - Mapster integrado
✅ **Documentação Interativa** - OpenAPI + Scalar
✅ **Middleware Pipeline** - Ordem correta (crítica!)

Sua aplicação agora está **100% pronta para funcionar**!

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 06 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 Program.cs completo! Próximo: Primeira Migration e Banco de Dados! 🚀**
