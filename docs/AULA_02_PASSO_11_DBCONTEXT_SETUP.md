# 🎯 PASSO 11: DbContext Setup - Configuração Completa

## 🎯 Objetivo

Criar a classe `NexusDbContext` que herda de `DbContext` do Entity Framework Core e integra **todas as configurações** dos passos anteriores: ClienteConfiguration, EnderecoConfiguration, QueryFilters globais, e OnModelCreating. Esta é a **coluna vertebral** do acesso a dados.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Infrastructure/
    └── Data/
        └── NexusDbContext.cs    ← CRIAR (DbContext principal)
```

---

## 📚 Conceito

### O que é DbContext?

O `DbContext` é a **ponte entre o código C# e o banco de dados**. Ele:

- Gerencia todas as entidades
- Rastreia mudanças (change tracking)
- Executa queries
- Persiste dados (SaveChanges)

### Responsabilidades do NexusDbContext

```text
┌─────────────────────────────────────────┐
│         NexusDbContext                  │
├─────────────────────────────────────────┤
│ Herda: DbContext                        │
│                                         │
│ DbSets:                                 │
│  ├─ Clientes                            │
│  └─ Enderecos                           │
│                                         │
│ OnModelCreating():                      │
│  ├─ ApplyQueryFilters()                 │
│  ├─ ApplyConfiguration(ClienteConfig)   │
│  ├─ ApplyConfiguration(EnderecoConfig)  │
│  └─ Seed data (futuro)                  │
│                                         │
│ Métodos:                                │
│  ├─ SaveChangesAsync()                  │
│  └─ SaveChanges()                       │
└─────────────────────────────────────────┘
```

### Fluxo de Dados

```text
Application Layer
       ↓
   Repositories (PASSO 13)
       ↓
   NexusDbContext ← ← ← ← (VOCÊ ESTÁ AQUI)
       ↓
ClienteConfiguration + EnderecoConfiguration
       ↓
QueryFilters
       ↓
SQL Server Database
```

---

## 🔍 Detalhes

### DbSets - Coleções Queryáveis

```csharp
public DbSet<Cliente> Clientes { get; set; }      // Tabela Clientes
public DbSet<Endereco> Enderecos { get; set; }    // Tabela Enderecos
```

Depois de adicionar DbSets, você pode fazer queries:

```csharp
var cliente = await context.Clientes
    .Where(c => c.Email.Valor == "joao@mail.com")
    .FirstOrDefaultAsync();

var enderecos = await context.Enderecos
    .Where(e => e.ClienteId == clienteId)
    .ToListAsync();
```

### OnModelCreating - Aplicar Configurações

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // 1. Aplicar Query Filters Globais
    modelBuilder.ApplyQueryFilters();

    // 2. Aplicar Configurações de Mapeamento
    modelBuilder.ApplyConfiguration(new ClienteConfiguration());
    modelBuilder.ApplyConfiguration(new EnderecoConfiguration());

    // 3. Seed Data (futuro - adicionar dados iniciais)
    // SeedData(modelBuilder);

    base.OnModelCreating(modelBuilder);
}
```

### SaveChangesAsync - Persistir Dados

```csharp
// Criar novo cliente
var cliente = Cliente.Criar(
    email: Email.Criar("novo@mail.com"),
    cpf: Cpf.Criar("12345678900"),
    role: Role.Cliente
);

// Adicionar ao DbSet
context.Clientes.Add(cliente);

// Salvar no banco (INSERT)
await context.SaveChangesAsync();
```

---

## 💡 Por que?

1. **Centralização**: Um único ponto de entrada para dados
2. **Change Tracking**: EF rastreia automaticamente mudanças
3. **Queries LINQ**: Escrever queries em C# (não SQL)
4. **Migrations**: EF gera mudanças de schema automaticamente
5. **Validação**: Aplicar regras antes de salvar
6. **Auditoria**: Interceptar SaveChanges para logs

---

## ✅ Resultado Esperado

### Uso do DbContext

```csharp
// Em um serviço/repositório
public class ClienteService
{
    private readonly NexusDbContext _context;

    public ClienteService(NexusDbContext context)
    {
        _context = context;
    }

    public async Task<Cliente> CriarClienteAsync(string email, string cpf)
    {
        var novoCliente = Cliente.Criar(
            email: Email.Criar(email),
            cpf: Cpf.Criar(cpf)
        );

        _context.Clientes.Add(novoCliente);
        await _context.SaveChangesAsync();

        return novoCliente;
    }

    public async Task<Cliente> BuscarPorEmailAsync(string email)
    {
        // ✅ Query Filter aplicado automaticamente
        return await _context.Clientes
            .FirstOrDefaultAsync(c => c.Email.Valor == email);
    }

    public async Task DesativarClienteAsync(Guid id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente != null)
        {
            cliente.Desativar();
            _context.Clientes.Update(cliente);
            await _context.SaveChangesAsync();
        }
    }
}
```

### Queries Executadas

```sql
-- BuscarPorEmailAsync
SELECT TOP 1 [c].[ClienteId], [c].[Email], [c].[Cpf], [c].[Role], 
             [c].[DataCriacao], [c].[DataUltimaAtualizacao], [c].[Ativo]
FROM [Clientes] AS [c]
WHERE [c].[Ativo] = CAST(1 AS bit)                    ← Query filter
  AND [c].[Email] = 'email@example.com'               ← Seu where
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `NexusDbContext.cs` criado em `Infrastructure/Data/`
- ✅ Herda de `DbContext`
- ✅ DbSet<Cliente> Clientes { get; set; }
- ✅ DbSet<Endereco> Enderecos { get; set; }
- ✅ OnModelCreating() chama ApplyQueryFilters()
- ✅ OnModelCreating() aplica ClienteConfiguration
- ✅ OnModelCreating() aplica EnderecoConfiguration
- ✅ Classe compila sem erros
- ✅ Pode ser injetada via Dependency Injection

---

## 📄 Arquivo Completo

### NexusDbContext.cs

```csharp
using System;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Domain.Entities;
using NexusEcommerce.Infrastructure.Data.Configurations;
using NexusEcommerce.Infrastructure.Data.Extensions;

namespace NexusEcommerce.Infrastructure.Data
{
    /// <summary>
    /// DbContext principal do projeto Nexus Ecommerce
    /// Gerencia todas as entidades de domínio e suas configurações
    /// Integra EF Core com Domain-Driven Design
    /// </summary>
    public class NexusDbContext : DbContext
    {
        /// <summary>
        /// Construtor do DbContext
        /// </summary>
        /// <param name="options">Opções de configuração (connection string, provider)</param>
        public NexusDbContext(DbContextOptions<NexusDbContext> options)
            : base(options)
        {
        }

        // ====================================================================
        // DbSets - Coleções queryáveis para cada entidade
        // ====================================================================

        /// <summary>
        /// DbSet para a entidade Cliente
        /// Permite queries LINQ como: context.Clientes.Where(...).ToListAsync()
        /// 
        /// Tabela mapeada: Clientes
        /// Query filter aplicado automaticamente: WHERE Ativo = true
        /// </summary>
        public DbSet<Cliente> Clientes { get; set; }

        /// <summary>
        /// DbSet para a entidade Endereco
        /// Permite queries LINQ como: context.Enderecos.Where(...).ToListAsync()
        /// 
        /// Tabela mapeada: Enderecos
        /// Query filter aplicado automaticamente: WHERE Ativo = true
        /// </summary>
        public DbSet<Endereco> Enderecos { get; set; }

        // ====================================================================
        // OVERRIDE: OnModelCreating - Configurar Model (Fluent API)
        // ====================================================================

        /// <summary>
        /// Método chamado pelo EF Core durante a inicialização do modelo
        /// Aqui aplicamos todas as configurações de mapeamento e constraints
        /// </summary>
        /// <param name="modelBuilder">Model builder para configurar entidades</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            if (modelBuilder == null)
                throw new ArgumentNullException(nameof(modelBuilder), "ModelBuilder não pode ser nulo");

            // ====================================================================
            // 1. APLICAR QUERY FILTERS GLOBAIS (Soft Delete)
            // ====================================================================
            /// <summary>
            /// Aplica query filters para implementar soft delete global
            /// Todas as queries retornarão apenas registros com Ativo = true
            /// 
            /// Efeito:
            /// - Cliente com Ativo = false não aparece em SELECT
            /// - Endereco com Ativo = false não aparece em SELECT
            /// - UPDATE/DELETE também respeitam o filtro
            /// 
            /// Ver: PASSO 10 - Query Filters
            /// </summary>
            modelBuilder.ApplyQueryFilters();

            // ====================================================================
            // 2. APLICAR CONFIGURAÇÕES DE ENTIDADES (EF Fluent API)
            // ====================================================================

            /// <summary>
            /// Aplica configuração do mapeamento para Cliente
            /// 
            /// Configura:
            /// - Chave primária (ClienteId)
            /// - Value Objects (Email, Cpf como owned types)
            /// - Enumerações (Role como int)
            /// - Índices (Email, Cpf, Ativo)
            /// - Relacionamento 1:N com Endereco (HasMany/WithOne)
            /// 
            /// Ver: PASSO 08 - EF Configuration Cliente
            /// </summary>
            modelBuilder.ApplyConfiguration(new ClienteConfiguration());

            /// <summary>
            /// Aplica configuração do mapeamento para Endereco
            /// 
            /// Configura:
            /// - Chave primária (EnderecoId)
            /// - Chave estrangeira (ClienteId -> Cliente)
            /// - Propriedades (Rua, Numero, Cidade, etc)
            /// - Propriedades opcionais (Complemento, Latitude, Longitude)
            /// - Índices simples e compostos
            /// - Relacionamento inverso WithOne(Cliente)
            /// 
            /// Ver: PASSO 09 - EF Configuration Endereco
            /// </summary>
            modelBuilder.ApplyConfiguration(new EnderecoConfiguration());

            // ====================================================================
            // 3. SEED DATA (OPCIONAL - Dados Iniciais)
            // ====================================================================
            /// <summary>
            /// Você pode adicionar dados iniciais aqui via:
            /// modelBuilder.Entity<Cliente>().HasData(...)
            /// 
            /// Descomente quando precisar de seed data
            /// Ver: PASSO XX - Seed Data
            /// </summary>
            // SeedData(modelBuilder);

            // ====================================================================
            // 4. CHAMAR BASE
            // ====================================================================
            base.OnModelCreating(modelBuilder);
        }

        // ====================================================================
        // OVERRIDE: SaveChangesAsync - Hook antes de salvar
        // ====================================================================

        /// <summary>
        /// Salva todas as mudanças rastreadas para o banco de dados
        /// Pode ser usado para adicionar lógica de auditoria
        /// </summary>
        public override async System.Threading.Tasks.Task<int> SaveChangesAsync(
            System.Threading.CancellationToken cancellationToken = default)
        {
            // ✅ Você pode adicionar lógica aqui antes de salvar:
            // - Atualizar DataUltimaAtualizacao automaticamente
            // - Registrar logs de auditoria
            // - Validar regras de negócio

            // Exemplo (opcional):
            // var entries = ChangeTracker.Entries<Entity>()
            //     .Where(e => e.State == EntityState.Modified);
            // foreach (var entry in entries)
            // {
            //     entry.Entity.DataUltimaAtualizacao = DateTime.UtcNow;
            // }

            return await base.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Versão síncrona de SaveChanges (use SaveChangesAsync quando possível)
        /// </summary>
        public override int SaveChanges()
        {
            return base.SaveChanges();
        }

        // ====================================================================
        // MÉTODO: SeedData (Optional - Para Dados Iniciais)
        // ====================================================================

        /// <summary>
        /// Adiciona dados iniciais ao banco (seed data)
        /// Chamado automaticamente em OnModelCreating
        /// </summary>
        /// <param name="modelBuilder">Model builder para adicionar dados</param>
        /// <remarks>
        /// Exemplo de uso:
        /// 
        /// private static void SeedData(ModelBuilder modelBuilder)
        /// {
        ///     var clienteId = Guid.NewGuid();
        ///     var cliente = Cliente.Criar(
        ///         email: Email.Criar("admin@nexus.com"),
        ///         cpf: Cpf.Criar("12345678900"),
        ///         role: Role.Admin
        ///     );
        ///     
        ///     modelBuilder.Entity<Cliente>().HasData(cliente);
        /// }
        /// </remarks>
        private static void SeedData(ModelBuilder modelBuilder)
        {
            // Descomente e implemente conforme necessário
            // SeedClientes(modelBuilder);
            // SeedEnderecos(modelBuilder);
        }
    }
}
```

### Estrutura de Pastas Resultante

```text
src/
└── Infrastructure/
    └── Data/
        ├── NexusDbContext.cs                    ← DbContext (PASSO 11)
        ├── Configurations/
        │   ├── ClienteConfiguration.cs          ← (PASSO 08)
        │   └── EnderecoConfiguration.cs         ← (PASSO 09)
        └── Extensions/
            └── QueryFilterExtensions.cs         ← (PASSO 10)
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 12: Connection String e Configuração

No próximo passo, configuraremos a connection string no `appsettings.json` e registraremos o DbContext no serviço de DI (Dependency Injection) da aplicação.

**Arquivo a Criar**: `AULA_02_PASSO_12_CONNECTION_STRING.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 11 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Configurar connection string e DI.
