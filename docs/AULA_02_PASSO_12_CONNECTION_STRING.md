# 🎯 PASSO 12: Connection String e Configuração de Ambiente

## 🎯 Objetivo

Configurar a **connection string** do SQL Server no arquivo `appsettings.json` e registrar o `NexusDbContext` no **Dependency Injection (DI)** da aplicação. Isso permite que o DbContext seja injetado em serviços e controladores automaticamente.

---

## 📂 Arquivos a Criar/Modificar

```text
├── appsettings.json               ← Modificar (adicionar ConnectionStrings)
├── appsettings.Development.json   ← Criar/Modificar (config local)
├── appsettings.Production.json    ← Criar (config produção)
│
└── src/
    ├── Program.cs                 ← Modificar (registrar DbContext em DI)
    └── Extensions/
        └── ServiceExtensions.cs    ← Criar (organizar registros de DI)
```

---

## 📚 Conceito

### Connection String - O que é?

Uma **connection string** é uma sequência de texto que contém informações para conectar ao banco de dados:

```text
Data Source=localhost;Initial Catalog=NexusDb;Integrated Security=true;
^----------^          ^-----------------^     ^-------------------^
Servidor            Banco de dados          Autenticação
```

### Partes da Connection String

| Parte | Valor | Descrição |
|-------|-------|-----------|
| **Data Source** | localhost | Host/IP do SQL Server |
| **Initial Catalog** | NexusDb | Nome do banco de dados |
| **User Id** | sa | Usuário (opcional, se não for integrated) |
| **Password** | ... | Senha (opcional) |
| **Integrated Security** | true | Usar autenticação Windows |

### Dependency Injection - O que é?

Dependency Injection permite que o DbContext seja **injetado automaticamente** em qualquer classe:

```csharp
// SEM DI (manual, ruim):
var context = new NexusDbContext(options);  // ❌ Precisa criar manualmente

// COM DI (melhor):
public class ClienteService
{
    public ClienteService(NexusDbContext context)  // ✅ Injetado automaticamente
    {
        _context = context;
    }
}
```

---

## 🔍 Detalhes

### Connection Strings por Ambiente

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=localhost;Initial Catalog=NexusDb;Integrated Security=true;Encrypt=false;",
    "Development": "Data Source=(localdb)\\mssqllocaldb;Initial Catalog=NexusDb_Dev;Integrated Security=true;",
    "Production": "Data Source=prod-server.database.windows.net;Initial Catalog=NexusDb_Prod;User Id=sa;Password=***;"
  }
}
```

### Registrar DbContext em DI

```csharp
// Em Program.cs
public static void Main(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);

    // Adicionar DbContext ao container de DI
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    builder.Services.AddDbContext<NexusDbContext>(options =>
        options.UseSqlServer(connectionString)
    );

    // ... resto da configuração
}
```

### Usar em Serviços

```csharp
public class ClienteService
{
    private readonly NexusDbContext _context;

    // ✅ DbContext é injetado automaticamente pelo DI
    public ClienteService(NexusDbContext context)
    {
        _context = context;
    }

    public async Task<Cliente> BuscarPorIdAsync(Guid id)
    {
        return await _context.Clientes.FindAsync(id);
    }
}
```

---

## 💡 Por que?

1. **Flexibilidade**: Connection string diferente por ambiente
2. **Segurança**: Não hardcoda dados sensíveis no código
3. **Automação**: DI gerencia ciclo de vida do DbContext
4. **Testabilidade**: Fácil fazer mock para testes
5. **Escalabilidade**: Adicionar novos serviços sem repetir configuração

---

## ✅ Resultado Esperado

### Estrutura de Configuração

```text
appsettings.json              ← Configuração base compartilhada
├── appsettings.Development.json   ← Sobrescreve em desenvolvimento
└── appsettings.Production.json    ← Sobrescreve em produção
```

### Ambiente de Execução

```text
Local Development:
  ASPNETCORE_ENVIRONMENT = Development
  → Usa appsettings.Development.json
  → Usa (localdb)\mssqllocaldb

Production Server:
  ASPNETCORE_ENVIRONMENT = Production
  → Usa appsettings.Production.json
  → Usa cloud SQL Server
```

---

## 📝 Verificação de Sucesso

- ✅ `appsettings.json` contém seção `ConnectionStrings`
- ✅ `ConnectionStrings` contém chave `DefaultConnection`
- ✅ Connection string aponta para servidor SQL válido
- ✅ `appsettings.Development.json` existe com valores locais
- ✅ `Program.cs` registra `AddDbContext<NexusDbContext>`
- ✅ Usa `UseSqlServer()` com connection string
- ✅ DI container está configurado
- ✅ DbContext pode ser injetado em serviços

---

## 📄 Arquivos Completos

### 1. appsettings.json (Base)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=localhost;Initial Catalog=NexusDb;Integrated Security=true;Encrypt=false;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  },
  "AllowedHosts": "*"
}
```

### 2. appsettings.Development.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=(localdb)\\mssqllocaldb;Initial Catalog=NexusDb_Dev;Integrated Security=true;Encrypt=false;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.EntityFrameworkCore.Database.Command": "Debug"
    }
  }
}
```

### 3. appsettings.Production.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=prod-nexus-db.database.windows.net;Initial Catalog=NexusDb_Prod;User Id=nexus_user;Password=${DB_PASSWORD};Encrypt=true;Connection Timeout=30;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  }
}
```

### 4. ServiceExtensions.cs (Extensão de DI)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NexusEcommerce.Infrastructure.Data;

namespace NexusEcommerce.Infrastructure.Extensions
{
    /// <summary>
    /// Extensões para registrar serviços de infraestrutura no Dependency Injection
    /// </summary>
    public static class ServiceExtensions
    {
        /// <summary>
        /// Registra o DbContext no container de DI
        /// </summary>
        /// <param name="services">Collection de serviços</param>
        /// <param name="configuration">Configuration da aplicação</param>
        /// <returns>IServiceCollection para permitir chaining</returns>
        /// <remarks>
        /// Uso em Program.cs:
        /// builder.Services.AddInfrastructureServices(builder.Configuration);
        /// </remarks>
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            // ================================================================
            // Registrar DbContext
            // ================================================================
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            
            if (string.IsNullOrEmpty(connectionString))
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' não encontrada em appsettings.json");

            services.AddDbContext<NexusDbContext>(options =>
            {
                // ✅ Usar SQL Server como provider
                options.UseSqlServer(
                    connectionString,
                    sqlServerOptionsAction: sqlOptions =>
                    {
                        // Habilitar resiliência de conexão (retry logic)
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 3,
                            maxRetryDelaySeconds: 10,
                            errorNumbersToAdd: null);

                        // Usar idioma invariante para evitar problemas de localização
                        sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                    });

                // ✅ Habilitar detalhes de query em development
                #if DEBUG
                options.EnableDetailedErrors();
                options.EnableSensitiveDataLogging();
                #endif
            });

            return services;
        }
    }
}
```

### 5. Program.cs (Registrar em DI)

```csharp
using NexusEcommerce.Infrastructure.Extensions;
using NexusEcommerce.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ========================================================================
// 1. ADICIONAR SERVIÇOS AO CONTAINER
// ========================================================================

// ✅ Registrar serviços de infraestrutura (inclui DbContext)
builder.Services.AddInfrastructureServices(builder.Configuration);

// Adicionar Controllers
builder.Services.AddControllers();

// Adicionar Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ========================================================================
// 2. CONSTRUIR APLICAÇÃO
// ========================================================================

var app = builder.Build();

// ========================================================================
// 3. CONFIGURAR PIPELINE HTTP
// ========================================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // ✅ Aplicar migrations automaticamente em development
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<NexusDbContext>();
        dbContext.Database.Migrate();
    }
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

// ========================================================================
// 4. EXECUTAR APLICAÇÃO
// ========================================================================

app.Run();
```

---

## 🔍 Resolução de Problemas

### Erro: "Connection string not found"

```text
❌ Erro: InvalidOperationException: Connection string 'DefaultConnection' not found

✅ Solução: Verificar appsettings.json:
{
  "ConnectionStrings": {
    "DefaultConnection": "..."  ← Deve existir
  }
}
```

### Erro: "Could not connect to server"

```text
❌ Erro: SqlException: A network or instance-specific error occurred while...

✅ Solução: Verificar se SQL Server está rodando
- Abrir SQL Server Management Studio
- Conectar a (local) ou (localdb)\mssqllocaldb
- Criar banco: CREATE DATABASE NexusDb;
```

### Erro: "Timeout"

```text
❌ Erro: TimeoutException: Timeout expired...

✅ Solução: Aumentar timeout ou verificar performance
Connection string: ...;Connection Timeout=60;
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 13: Repository Pattern

No próximo passo, criaremos a camada de **Repository** que encapsula todas as operações de dados usando o DbContext. Isso completa a separação entre lógica de negócio e acesso a dados.

**Arquivo a Criar**: `AULA_02_PASSO_13_REPOSITORY_PATTERN.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 12 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Criar abstrações de Repository.
