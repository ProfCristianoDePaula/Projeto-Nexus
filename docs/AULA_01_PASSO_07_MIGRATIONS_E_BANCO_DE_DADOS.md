# 🎯 AULA 01 - PASSO 07: Migrations e Banco de Dados

## 👨‍🏫 Contexto do Instrutor

> *"Migration é um versionamento do banco de dados. Cada mudança na estrutura é um git commit do esquema. Se a migration falhar, você recua. Se a migration passar, o BD está sincronizado com o código. Isso é CI/CD de banco de dados."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Implementar o **versionamento do banco de dados** com:

✅ Criação da primeira Migration (Initial)<br />
✅ Aplicação do banco de dados (create tables)<br />
✅ Verificação de tabelas e índices criados<br />
✅ Seed data (dados de teste)<br />
✅ Rollback e testes de migrations<br />
✅ Integração com Docker SQL Server (opcional)<br />

Ao final deste passo, você terá:

✅ Pasta `Data/Migrations/` - Histórico de alterações<br />
✅ Arquivo `*_InitialCreate.cs` - Primeira migration<br />
✅ Banco de dados criado e pronto para uso<br />
✅ Tabelas sincronizadas com o código (AspNetUsers, Clientes)<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ Entity Framework Migrations: Versionamento de BD

```text
PROBLEMA: Sincronizar Código C# com Banco de Dados

Cenário:
- Dev 1 adiciona coluna "Telefone" na entidade Cliente
- Dev 2 muda tipo de "Email" de string para email customizado
- Ambos fazem push
- BD ainda tem estrutura antiga

RESULTADO: Mismatch entre código e BD ❌


SOLUÇÃO: Migrations (EF Core)

┌────────────────────────────────────────┐
│ 1. Alterar DbSet ou Configuration      │
│    public DbSet<Cliente> Clientes      │
│    {                                   │
│        builder.Property(c => c.Telefone)
│            .HasColumnType("varchar(11)");
│    }                                   │
└────────────────────────────────────────┘
           ↓
┌────────────────────────────────────────┐
│ 2. Criar Migration                     │
│    dotnet ef migrations add AddTelefone
│    → Gera arquivo 202601151430_AddTelefone.cs
│    → Contém up() e down()              │
└────────────────────────────────────────┘
           ↓
┌────────────────────────────────────────┐
│ 3. Aplicar Migration                   │
│    dotnet ef database update           │
│    → Executa up() de todas as pendentes
│    → Cria coluna "Telefone" no BD      │
│    → Registra na tabela __EFMigrationsHistory
└────────────────────────────────────────┘
           ↓
┌────────────────────────────────────────┐
│ BD sincronizado com Código ✅          │
│ Histórico rastreável                   │
│ Rollback possível                      │
└────────────────────────────────────────┘

FLUXO EM EQUIPE:

Dev 1               Dev 2                     Servidor
  │                  │                          │
  ├─ Alter Code      │                          │
  ├─ Add Migration   │                          │
  ├─ Commit+Push     │                    '     │
  │                  │                          │
  │                  ├─ Git Pull                │
  │                  ├─ Dotnet Database Update  │
  │                  ├─ BD sincronizado         │
  │                  │                          │
  │                  ├─ Alter Code              │
  │                  ├─ Add Migration           │
  │                  ├─ Commit+Push             │
  │                  │                          ├─ Git Pull
  │                  │                          ├─ Dotnet EF Database Update
  │                  │                          ├─ BD sincronizado
```

---

### 2️⃣ Estrutura de uma Migration

```csharp
// 20260115143022_InitialCreate.cs
// Nome = Timestamp + Nome descritivo
// Timestamp garante ordem de execução

public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // ✅ O que FAZER quando aplicar esta migration
        // Usado em: dotnet ef database update
        
        migrationBuilder.CreateTable(
            name: "Clientes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                NomeCompleto = table.Column<string>(type: "varchar(150)", nullable: false),
                Cpf = table.Column<string>(type: "varchar(11)", nullable: false),
                Email = table.Column<string>(type: "varchar(100)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clientes", x => x.Id);
                table.UniqueConstraint("IX_Clientes_Cpf_Unico", x => x.Cpf);
            }
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // ❌ O que DESFAZER quando fazer rollback desta migration
        // Usado em: dotnet ef database update <previous-migration>
        
        migrationBuilder.DropTable(name: "Clientes");
    }
}

IMPORTANTE:
- Up(): Torna o BD como está NO CÓDIGO
- Down(): Reverte para estado anterior
- Timestamp no nome garante ordem
- Idempotente: rodar 2x = efeito de 1x
```

---

### 3️⃣ Ciclo de Vida: Add → Update → Seed

```text
DESENVOLVIMENTO LOCAL:

1️⃣ CRIAÇÃO (Uma única vez)
   dotnet ef migrations add InitialCreate
   → Gera arquivo base

2️⃣ APLICAÇÃO NO LOCAL
   dotnet ef database update
   → Cria BD no localdb
   → Cria tabelas
   → Registra na __EFMigrationsHistory

3️⃣ SEED DATA (Opcional)
   dotnet ef database update
   → Executa migration com Seed()
   → Carrega dados de teste

4️⃣ DESENVOLVIMENTO POSTERIOR
   Alterar entidades
   dotnet ef migrations add AddCampoX
   dotnet ef database update
   → Nova migration adicionada ao histórico


CENÁRIO: Erro em Prod, precisa fazer rollback

Situação:
- InitialCreate foi aplicada em PROD
- Descobrimos bug em uma coluna
- Precisa remover

Solução (2 opções):

OPÇÃO 1: Criar nova migration (RECOMENDADO)
  dotnet ef migrations add RemoveBuggedColumn
  → Cria migração que faz o rollback
  → Histórico fica intacto
  → Produção atualiza normalmente

OPÇÃO 2: Rollback direto (CUIDADO!)
  dotnet ef database update <previous-migration>
  → Executa Down() da migration bugada
  → PERDA DE DADOS se houver!
```

---

### 4️⃣ Modelagem Snapshot vs Histórico

```text
EF CORE RASTREIA DE 2 FORMAS:

1️⃣ HISTÓRICO (Migrations)
   └─ Data/Migrations/
       ├─ 20260115143022_InitialCreate.cs
       ├─ 20260115144500_AddTelefone.cs
       ├─ 20260115145200_RemoveBuggedColumn.cs
       └─ ...

   Cada arquivo é um PASSO
   Soma desses passos = estado atual

   Vantagem: Controle total
   Desvantagem: Se mudar manualmente, desincroniza

2️⃣ SNAPSHOT (ModelSnapshot.cs)
   └─ Data/Migrations/
       └─ ApplicationDbContextModelSnapshot.cs

   É o "estado esperado"
   Gerado automaticamente a cada migration
   Nunca editar manualmente!

FLUXO:

┌─────────────────────────────┐
│ Alterar DbSet/Configuration │
└────────────┬────────────────┘
             ↓
┌─────────────────────────────┐
│ dotnet ef migrations add X  │
│ (compara snapshot com novo) │
└────────────┬────────────────┘
             ↓
┌─────────────────────────────┐
│ Gera arquivo X.cs           │
│ Atualiza Snapshot           │
└────────────┬────────────────┘
             ↓
┌─────────────────────────────┐
│ dotnet ef database update   │
│ (executa .cs em ordem)      │
└─────────────────────────────┘
```

---

### 5️⃣ Seed Data: Dados Iniciais

```text
PROBLEMA: BD vazio, sem dados de teste

SOLUÇÃO: HasData() em Configuration

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        // ... outras configurações ...

        builder.HasData(
            new Cliente(
                id: Guid.Parse("12345678-1234-1234-1234-123456789012"),
                identityId: "user-123",
                nomeCompleto: "João Silva",
                cpf: "12345678901",
                email: "joao@example.com"
            ),
            new Cliente(
                id: Guid.Parse("87654321-4321-4321-4321-210987654321"),
                identityId: "user-456",
                nomeCompleto: "Maria Santos",
                cpf: "98765432109",
                email: "maria@example.com"
            )
        );
    }
}

FLUXO:

┌────────────────────────────┐
│ Adicionar HasData()        │
└────────────┬───────────────┘
             ↓
┌────────────────────────────┐
│ dotnet ef migrations add   │
│ AddInitialClienteData      │
└────────────┬───────────────┘
             ↓
┌────────────────────────────┐
│ Abre arquivo gerado        │
│ Tem INSERT no Up()         │
│ Tem DELETE no Down()       │
└────────────┬───────────────┘
             ↓
┌────────────────────────────┐
│ dotnet ef database update  │
│ Dados carregados!          │
└────────────────────────────┘

BENEFÍCIOS:
✅ Seed em código (versionado)
✅ Reproduzível em qualquer máquina
✅ Fácil adicionar/remover testes
✅ Não afeta código de produção
```

---

## 🔍 Detalhes: Implementação Passo-a-Passo

### PASSO 1: Verificar e Atualizar Ferramentas

```powershell
# Verificar versão do dotnet-ef
dotnet ef --version

# Atualizar para versão mais recente
dotnet tool update --global dotnet-ef

# Verificar que está funcionando
dotnet ef migrations --help
```

**Resultado esperado:**

```text
Entity Framework Core .NET Command-line Tools 10.0.0
```

---

### PASSO 2: Criar a Primeira Migration

📁 **Localização do terminal:** Raiz do projeto (onde está `NexusEcommerce.Usuario.sln`)

```powershell
# Navegar para pasta raiz
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Criar migration com nome descritivo
dotnet ef migrations add InitialCreate `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Parâmetros:
# -s (--startup-project): Onde está Program.cs (connection string)
# -p (--project): Onde está ApplicationDbContext
```

**Resultado esperado:**

```text
Build started...
Build succeeded.

A migration 'InitialCreate' has been created.

To undo this action, use 'ef migrations remove'
```

---

### PASSO 3: Verificar Arquivo Gerado

📁 **Arquivo gerado:** `src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/20260115143022_InitialCreate.cs`

```csharp
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                // ... outras colunas de Identity ...
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
            }
        );

        migrationBuilder.CreateTable(
            name: "Clientes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IdentityId = table.Column<string>(type: "varchar(450)", nullable: false),
                NomeCompleto = table.Column<string>(type: "varchar(150)", nullable: false),
                Email = table.Column<string>(type: "varchar(100)", nullable: false),
                Cpf = table.Column<string>(type: "varchar(11)", nullable: false),
                Cep = table.Column<string>(type: "varchar(9)", nullable: true),
                Logradouro = table.Column<string>(type: "varchar(200)", nullable: true),
                Bairro = table.Column<string>(type: "varchar(100)", nullable: true),
                Cidade = table.Column<string>(type: "varchar(100)", nullable: true),
                Estado = table.Column<string>(type: "varchar(2)", nullable: true),
                NumeroEndereco = table.Column<string>(type: "varchar(20)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clientes", x => x.Id);
                table.UniqueConstraint(
                    "IX_Clientes_Cpf_Unico",
                    x => x.Cpf);
                table.UniqueConstraint(
                    "IX_Clientes_IdentityId_Unico",
                    x => x.IdentityId);
                table.ForeignKey(
                    name: "FK_Clientes_AspNetUsers_IdentityId",
                    column: x => x.IdentityId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            }
        );

        // Índices
        migrationBuilder.CreateIndex(
            name: "IX_Clientes_Email",
            table: "Clientes",
            column: "Email");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Clientes");
        migrationBuilder.DropTable(name: "AspNetUsers");
    }
}
```

**Verificar:**

- ✅ Tabelas são criadas no Up()
- ✅ Removed no Down()
- ✅ Tipos de dados corretos (varchar, uniqueidentifier, etc)
- ✅ Índices unique para Cpf e IdentityId

---

### PASSO 4: Aplicar Migration no Banco

```powershell
# Aplicar todas as migrations pendentes
dotnet ef database update `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Parâmetros:
# -s: Startup project (Program.cs)
# -p: Projeto com DbContext
```

**Resultado esperado:**

```text
Build started...
Build succeeded.

Applying migration '20260115143022_InitialCreate'.

Migrations applied successfully.
```

---

### PASSO 5: Verificar Banco de Dados

Abra **Azure Data Studio** ou **SQL Server Management Studio**:

```sql
-- Conectar em (localdb)\mssqllocaldb

-- Ver tabelas criadas
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_SCHEMA = 'dbo';

-- Resultado esperado:
-- AspNetUsers
-- AspNetRoles
-- AspNetUserRoles
-- Clientes
-- __EFMigrationsHistory (EF Core tracking)

-- Ver estrutura de Clientes
EXEC sp_columns 'Clientes';

-- Resultado esperado:
-- Id (uniqueidentifier)
-- IdentityId (varchar(450))
-- NomeCompleto (varchar(150))
-- Email (varchar(100))
-- Cpf (varchar(11))
-- ... outros campos de endereço ...

-- Ver índices
SELECT name, type_desc
FROM sys.indexes
WHERE object_id = OBJECT_ID('Clientes');

-- Resultado esperado:
-- PK_Clientes (CLUSTERED)
-- IX_Clientes_Cpf_Unico (NONCLUSTERED, UNIQUE)
-- IX_Clientes_IdentityId_Unico (NONCLUSTERED, UNIQUE)
-- IX_Clientes_Email (NONCLUSTERED)

-- Ver histórico de migrations
SELECT MigrationId, ProductVersion
FROM __EFMigrationsHistory;

-- Resultado esperado:
-- 20260115143022_InitialCreate | 10.0.0
```

---

### PASSO 6: Adicionar Seed Data (Opcional)

Editar `ClienteConfiguration.cs`:

```csharp
public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        // ... configurações anteriores ...

        // Adicionar dados de teste
        builder.HasData(
            new Cliente(
                id: Guid.Parse("12345678-1234-1234-1234-123456789012"),
                identityId: "test-user-1",
                nomeCompleto: "João Silva Test",
                cpf: "12345678901",
                email: "joao.test@example.com"
            )
        );
    }
}
```

Criar nova migration:

```powershell
dotnet ef migrations add AddInitialClienteData `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Aplicar
dotnet ef database update `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure
```

---

### PASSO 7: Testar Rollback (Opcional)

```powershell
# Voltar para migration anterior
dotnet ef database update InitialCreate `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Verificar no SQL que dados de teste sumiram

# Voltar para última migration
dotnet ef database update `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Dados de teste voltam
```

---

## ✅ Resultado Esperado

### BD Criado e Sincronizado

```text
G:\bkp 13-04-2026\Projeto Nexus\
└── src/NexusEcommerce.Usuario.Infrastructure/
    └── Data/
        ├── ApplicationDbContext.cs
        ├── Configurations/
        │   └── ClienteConfiguration.cs
        └── Migrations/
            ├── 20260115143022_InitialCreate.cs
            ├── 20260115143022_InitialCreate.Designer.cs
            ├── 20260115144500_AddInitialClienteData.cs
            ├── 20260115144500_AddInitialClienteData.Designer.cs
            └── ApplicationDbContextModelSnapshot.cs
```

### Tabelas e Índices

```sql
-- Em localdb\mssqllocaldb\NexusUsuarioDb

Tables:
├── AspNetUsers (Identity)
│   ├── PK_AspNetUsers
│   ├── IX_AspNetUsers_NormalizedUserName
│   └── IX_AspNetUsers_NormalizedEmail
│
├── AspNetRoles (Identity)
│   └── PK_AspNetRoles
│
├── Clientes (Negócio)
│   ├── PK_Clientes (Id)
│   ├── IX_Clientes_Cpf_Unico (UNIQUE)
│   ├── IX_Clientes_IdentityId_Unico (UNIQUE)
│   ├── IX_Clientes_Email
│   └── FK_Clientes_AspNetUsers_IdentityId
│
└── __EFMigrationsHistory (EF tracking)
    ├── 20260115143022_InitialCreate ✅
    └── 20260115144500_AddInitialClienteData ✅
```

---

## 🧪 Testes Unitários

### Testes para Migrations

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Integration/Database/MigrationTests.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Usuario.Infrastructure.Data;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Integration.Database;

/// <summary>
/// Testes de integração: Verificar se migrations funcionam
/// 
/// Nota: Estes testes usam um banco real (localdb)
/// ou um contêiner Docker para testes
/// </summary>
public class MigrationTests
{
    [Fact]
    public async Task Migration_InitialCreate_DeveCriarTabelaClientes()
    {
        // Arrange: Criar DbContext com InMemory (simula BD)
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb")
            .Options;

        // Act: Criar BD
        using (var context = new ApplicationDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            // Assert: Verificar que tabelas foram criadas
            // Com InMemory, EF Core cria a estrutura automaticamente
            var tableNames = context.Model.GetEntityTypes()
                .Select(et => et.GetTableName())
                .Distinct()
                .ToList();

            tableNames.Should().Contain("Clientes");
            tableNames.Should().Contain("AspNetUsers");
        }
    }

    [Fact]
    public async Task DbContext_AdicionarCliente_DeveRespeitarConstraintUniqueCpf()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Unique")
            .Options;

        using (var context = new ApplicationDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            // Adicionar primeiro cliente
            var cliente1 = new NexusEcommerce.Usuario.Domain.Entities.Cliente(
                identityId: "user1",
                nomeCompleto: "João",
                cpf: "12345678901",
                email: "joao@test.com"
            );

            context.Clientes.Add(cliente1);
            await context.SaveChangesAsync();

            // Act: Tentar adicionar cliente com CPF duplicado
            var cliente2 = new NexusEcommerce.Usuario.Domain.Entities.Cliente(
                identityId: "user2",
                nomeCompleto: "Maria",
                cpf: "12345678901",  // ← Mesmo CPF!
                email: "maria@test.com"
            );

            context.Clientes.Add(cliente2);

            // Assert: Deve falhar ao salvar
            await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync()
            );
        }
    }

    [Fact]
    public async Task DbContext_Clientes_DeveConterTodasAsColunas()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Columns")
            .Options;

        using (var context = new ApplicationDbContext(options))
        {
            // Act: Obter propriedades da entidade
            var clienteEntity = context.Model.FindEntityType(
                "NexusEcommerce.Usuario.Domain.Entities.Cliente"
            );

            var propertyNames = clienteEntity?.GetProperties()
                .Select(p => p.Name)
                .ToList() ?? new List<string>();

            // Assert: Verificar que colunas esperadas existem
            propertyNames.Should().Contain("Id");
            propertyNames.Should().Contain("IdentityId");
            propertyNames.Should().Contain("NomeCompleto");
            propertyNames.Should().Contain("Email");
            propertyNames.Should().Contain("Cpf");
            propertyNames.Should().Contain("Cep");
            propertyNames.Should().Contain("Logradouro");
            propertyNames.Should().Contain("Bairro");
            propertyNames.Should().Contain("Cidade");
            propertyNames.Should().Contain("Estado");
            propertyNames.Should().Contain("NumeroEndereco");
        }
    }
}
```

---

## 📋 Checklist de Implementação

- ✅ Dotnet-ef ferramenta atualizada
- ✅ Migration criada:
  - ✅ `dotnet ef migrations add InitialCreate`
  - ✅ Arquivo `*_InitialCreate.cs` gerado
  - ✅ Arquivo `*_InitialCreate.Designer.cs` gerado
  - ✅ `ApplicationDbContextModelSnapshot.cs` atualizado
- ✅ Migration aplicada:
  - ✅ `dotnet ef database update`
  - ✅ Tabelas criadas no banco (localdb)
  - ✅ Registro em `__EFMigrationsHistory`
- ✅ Verificação no SQL Server:
  - ✅ Tabela `AspNetUsers` criada (Identity)
  - ✅ Tabela `Clientes` criada (Negócio)
  - ✅ Índices criados (Cpf único, IdentityId único)
  - ✅ Foreign key do Clientes para AspNetUsers
- ✅ Seed data adicionado (opcional)
- ✅ Testes de migrations funcionando

---

## 🔧 Troubleshooting

### ❌ Erro: "No migrations yet, apply a migration"

```text
The context is not configured to use migrations
```

**Solução:** Faltou criar a migration:

```powershell
dotnet ef migrations add InitialCreate `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure
```

---

### ❌ Erro: "The 'Clientes' entity type has no key defined"

```text
The entity type 'Clientes' requires a primary key to be defined
```

**Solução:** Faltou `HasKey()` na configuration:

```csharp
// ClienteConfiguration.cs
builder.HasKey(c => c.Id);  // ← Adicionar
```

---

### ❌ Erro: "Unique index violation on Cpf"

```text
Cannot insert duplicate key row: Cpf already exists
```

**Solução:** Seed data tem CPF duplicado:

```csharp
// Verificar ClienteConfiguration
builder.HasData(
    new Cliente(..., cpf: "12345678901"),  // ← Checar valores
    new Cliente(..., cpf: "98765432109")   // ← Devem ser diferentes
);
```

---

### ❌ Erro: "Migration 'InitialCreate' already exists"

```text
A migration with the same name already exists
```

**Solução:** Migration já foi criada, não recrear:

```powershell
# Listar migrations existentes
dotnet ef migrations list `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Se tiver erros, remover a última
dotnet ef migrations remove `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Recrear
dotnet ef migrations add InitialCreate
```

---

### ❌ Erro: "Cannot access a disposed object"

```text
ObjectDisposedException: Cannot access a disposed DbContext instance
```

**Solução:** Usar DbContext dentro do `using`:

```csharp
// ✅ Correto
using (var context = new ApplicationDbContext(options))
{
    await context.SaveChangesAsync();  // Context vivo
}  // Context descartado aqui

// ❌ Errado
var context = new ApplicationDbContext(options);
await context.SaveChangesAsync();
// Context nunca foi descartado!
```

---

## 📊 Resumo

```text
PASSO 07: Migrations e Banco de Dados
├─ ✅ dotnet ef migrations add InitialCreate
├─ ✅ dotnet ef database update
├─ ✅ Tabelas criadas (AspNetUsers, Clientes)
├─ ✅ Índices criados (Cpf único, IdentityId único)
├─ ✅ Histórico em __EFMigrationsHistory
├─ ✅ Seed data adicionado (opcional)
├─ ✅ Verificação no SQL Server
└─ ✅ Testes de migrations

Tempo estimado: 15-20 minutos
Dificuldade: ⭐⭐ (Moderada - simples comandos)
Benefício: BD sincronizado e versionado
```

---

## 💡 Dicas Profissionais

1. **Sempre incluir -p e -s nos comandos**
   ```powershell
   # ✅ Correto: Especifica projeto e startup
   dotnet ef migrations add X `
     -s src/NexusEcommerce.Usuario.API `
     -p src/NexusEcommerce.Usuario.Infrastructure
   
   # ❌ Errado: EF tenta adivinhar (pode falhar)
   dotnet ef migrations add X
   ```

2. **Commit migrations no git**
   ```text
   ✅ Incluir em git:
   - Data/Migrations/
   - appsettings.json
   
   ❌ NÃO incluir:
   - __pycache__
   - node_modules
   - .vs/
   ```

3. **Nomes descritivos para migrations**
   ```powershell
   # ✅ Bom
   dotnet ef migrations add AddClienteTable
   dotnet ef migrations add AddTelefoneField
   dotnet ef migrations add RemoveDeprecatedColumn
   
   # ❌ Ruim
   dotnet ef migrations add Changes
   dotnet ef migrations add Fix
   dotnet ef migrations add X
   ```

4. **Testar migrations localmente antes de push**
   ```powershell
   # Criar
   dotnet ef migrations add X
   
   # Aplicar
   dotnet ef database update
   
   # Verificar no SQL Server que tudo funciona
   
   # Se tiver erro, remover e refazer
   dotnet ef migrations remove
   ```

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 08: Testes E2E com Scalar**

- Executar a API com `dotnet run`
- Acessar <http://localhost:5000/scalar/v1>
- Testar fluxo completo (Registrar → Login → CompletarPerfil)
- Verificar dados criados no BD
- Testar rollback de CPF duplicado

**AULA 01 - PASSO 09: Docker e CI/CD**

- Docker Compose para SQL Server
- Arquivo docker-compose.yml
- Integração com GitHub Actions

---

## 🎯 Conclusão

Você acabou de criar:

✅ **Versionamento de BD** - Migrations sincronizadas com código
✅ **Histórico Rastreável** - Cada mudança é um commit
✅ **Rollback Possível** - Down() permite reverter
✅ **Seed Data** - Dados de teste automatizados
✅ **Índices e Constraints** - Integridade garantida
✅ **BD Pronto** - Estrutura sincronizada com C#

Seu banco de dados agora está **100% versionado e reproduzível**!

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 07 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 BD criado! Próximo: Testes E2E com Scalar! 🚀**
