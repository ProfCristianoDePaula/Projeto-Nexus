# 📚 GUIA COMPLETO: PASSO 13 + PASSO 14 - PASSO A PASSO PARA ALUNOS

## 🎯 OBJETIVO GERAL

Implementar o sistema completo de autenticação com JWT, Refresh Tokens e Role-Based Access Control (RBAC).

---

# 🔧 PASSO 13: Registrar IAutenticacaoService no Program.cs

## O que é?

**Injeção de Dependência (DI)**: registrar a interface `IAutenticacaoService` e sua implementação `AutenticacaoService` no container de DI do ASP.NET Core.

## Por quê?

Sem DI: `AuthController` teria que criar manualmente `AutenticacaoService` (acoplamento forte)
```csharp
// ❌ ERRADO
public class AuthController
{
    private AutenticacaoService _service = new AutenticacaoService(...);
}
```

Com DI: ASP.NET Core injeta automaticamente (desacoplamento)
```csharp
// ✅ CORRETO
public class AuthController(IAutenticacaoService service) : ControllerBase
{
    // Pronto para usar!
}
```

## 📍 LOCALIZAÇÃO NO CODE

**Arquivo**: `src/NexusEcommerce.Usuario.API/Program.cs`

**Seção**: "2. INJEÇÃO DE DEPENDÊNCIA (DI)"

## 📝 MUDANÇA NECESSÁRIA

### ❌ ANTES (PASSO 12)

```csharp
// 2. INJEÇÃO DE DEPENDÊNCIA (DI)
builder.Services.AddHttpClient<IConsultaCepService, ViaCepService>();
builder.Services.AddScoped<IClienteService, ClienteService>();

// TokenService: Geração e validação de JWT + Refresh Tokens
builder.Services.AddScoped<ITokenService, TokenService>();

// Mapster
builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
builder.Services.AddScoped<IMapper, ServiceMapper>();
```

### ✅ DEPOIS (PASSO 13)

```csharp
// 2. INJEÇÃO DE DEPENDÊNCIA (DI)
builder.Services.AddHttpClient<IConsultaCepService, ViaCepService>();
builder.Services.AddScoped<IClienteService, ClienteService>();

// TokenService: Geração e validação de JWT + Refresh Tokens
builder.Services.AddScoped<ITokenService, TokenService>();

// ✨ AutenticacaoService (PASSO 13)
// Orquestra todas as operações de autenticação: login, refresh, logout, listagem, roles
// Dependências:
// - UserManager<IdentityUser> → Gerencia usuários (Identity)
// - ApplicationDbContext → Acesso ao banco (RefreshTokens)
// - IClienteService → Busca dados do cliente
// - ITokenService → Gera/valida tokens
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();

// Mapster
builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
builder.Services.AddScoped<IMapper, ServiceMapper>();
```

## 🔑 CONCEITOS IMPORTANTES

### Ciclos de Vida

```csharp
// 1. AddTransient - Nova instância SEMPRE
builder.Services.AddTransient<IService, Service>();

// 2. AddScoped - Uma instância POR REQUISIÇÃO HTTP (✅ USAMOS ESTE)
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();

// 3. AddSingleton - UMA INSTÂNCIA para toda a aplicação
builder.Services.AddSingleton<IConfiguration>();
```

**Por que Scoped?**
- AutenticacaoService usa `ApplicationDbContext`
- DbContext DEVE ser Scoped (rastreia mudanças por requisição)
- Cada requisição HTTP → novo scope → novo DbContext

### Resolução de Dependências

```
AuthController
    ↓ pede: IAutenticacaoService
    ↓
DI Container
    ↓ cria: AutenticacaoService
        ↓ precisa de: UserManager<IdentityUser>  ✅ (Identity registra)
        ↓ precisa de: ApplicationDbContext        ✅ (AddDbContext registra)
        ↓ precisa de: IClienteService             ✅ (AddScoped registra)
        ↓ precisa de: ITokenService               ✅ (AddScoped registra)
    ↓ injeta em: AuthController
```

## ✅ VERIFICAÇÃO

Depois de adicionar a linha:

```bash
# 1. Build sem erros
dotnet build

# ✅ Se compilar = tudo certo!
# ❌ Se houver erro = verificar se esqueceu alguma dependência
```

---

# 🗄️ PASSO 14: Database Migrations - GUIA COMPLETO

## O que é Migration?

```
Migration = Arquivo que descreve mudanças no banco de dados

Sem migration:
❌ Alterar banco manualmente (SQL scripts)
❌ Difícil de versionar
❌ Risco de inconsistências
❌ Não funciona em outros ambientes

Com migration:
✅ EF Core gera o SQL automaticamente
✅ Versionado no Git
✅ Reproducível
✅ Pode fazer rollback
```

## 📊 FLUXO DE MIGRATIONS

```
PASSO 1: Código C# (Models + Configurations)
├── Cliente { ... Role property ... }
├── RefreshToken { ... 9 properties ... }
└── RefreshTokenConfiguration { ... Entity Config ... }

         ↓

PASSO 2: Detectar mudanças
dotnet-ef migrations add AULA02_InitialMigration

         ↓

PASSO 3: Arquivo gerado
Migrations/
├── 20260414XXXXXX_AULA02_InitialMigration.cs (Up/Down)
├── 20260414XXXXXX_AULA02_InitialMigration.Designer.cs (metadata)
└── ApplicationDbContextModelSnapshot.cs (snapshot atual)

         ↓

PASSO 4: Aplicar ao banco
dotnet-ef database update

         ↓

PASSO 5: Banco atualizado
SQL Server
├── CREATE TABLE RefreshTokens
├── ADD COLUMN Role TO Clientes
└── CREATE INDEXES
```

## 🔧 INSTRUÇÕES PASSO A PASSO (SEM ERROS!)

### PRÉ-REQUISITOS

**1. EF Core CLI instalado**

```bash
# Verificar se tem
dotnet-ef --version

# Se não tiver, instalar
dotnet tool install --global dotnet-ef
```

**2. Build sem erros**

```bash
dotnet build

# ✅ Se disser "Build succeeded" = ok
# ❌ Se houver erros = corrigir antes de continuar
```

**3. Connection String configurada**

Verificar em `src/NexusEcommerce.Usuario.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexusEcommerce_Usuario;Trusted_Connection=true;TrustServerCertificate=true"
  }
}
```

Se não tiver, adicionar!

### ⚠️ SOLUÇÃO PARA O PROBLEMA ATUAL

**Problema**: Duas pastas de migrations criadas (`/Data/Migrations` e `/Migrations`)

**Solução**: Consolidar em UMA ÚNICA pasta

#### PASSO 1: Entrar no diretório correto

```bash
cd "G:\bkp 13-04-2026\Projeto Nexus"
```

#### PASSO 2: Remover migrations dangling (se houver)

```bash
# Remove última migration (se existir alguma pending)
dotnet-ef migrations remove --project "src/NexusEcommerce.Usuario.Infrastructure" --startup-project "src/NexusEcommerce.Usuario.API" --force
```

**Saída esperada:**
```
Removing migration '20260414XXXXXX_AULA02_InitialMigration'.
Removing model snapshot.
Done.
```

#### PASSO 3: Limpar arquivo de snapshot (se houver conflito)

Procurar e deletar:
- `src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/ApplicationDbContextModelSnapshot.cs` (se existir)
- `src/NexusEcommerce.Usuario.Infrastructure/Migrations/ApplicationDbContextModelSnapshot.cs` (deletar se houver duplicata)

#### PASSO 4: Criar migration LIMPA

```bash
dotnet-ef migrations add AULA02_InitialMigration `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API" `
  --output-dir "Migrations"
```

**Explicação dos parâmetros:**
- `migrations add` = criar nova migration
- `AULA02_InitialMigration` = nome da migration
- `--project` = projeto que contém DbContext
- `--startup-project` = projeto com Program.cs
- `--output-dir "Migrations"` = criar em pasta Migrations (raiz do projeto Infrastructure)

**Saída esperada:**
```
Build started...
Build succeeded.
Done. To undo this action, use 'ef migrations remove'
```

#### PASSO 5: VALIDAR arquivo gerado

Verificar que foi criado em:
```
src/NexusEcommerce.Usuario.Infrastructure/Migrations/20260414XXXXXX_AULA02_InitialMigration.cs
```

**Conteúdo deve ter:**

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    // Criar tabelas Identity (AspNetUsers, AspNetRoles, etc)
    // Criar tabela Clientes COM coluna Role
    // Criar tabela RefreshTokens COM 9 colunas
    // Criar índices
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    // Drop tables (reverso)
}
```

**Verificação CRÍTICA - O arquivo deve ter:**

```csharp
// ✅ RefreshTokens table
migrationBuilder.CreateTable(
    name: "RefreshTokens",
    columns: table => new
    {
        Id = table.Column<Guid>(...),
        IdentityUserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, ...), // ✅ 128!
        Token = table.Column<string>(type: "nvarchar(500)", maxLength: 500, ...),
        CriadoEm = table.Column<DateTime>(..., defaultValueSql: "GETUTCDATE()"),
        ExpiraEm = table.Column<DateTime>(...),
        Revogado = table.Column<bool>(..., defaultValue: false),
        RevogadoEm = table.Column<DateTime>(..., nullable: true),
        IpOrigem = table.Column<string>(type: "nvarchar(45)", ...),
        UserAgent = table.Column<string>(type: "nvarchar(500)", ...)
    },
    constraints: table =>
    {
        table.PrimaryKey("PK_RefreshTokens", x => x.Id);
        table.ForeignKey(
            name: "FK_RefreshTokens_AspNetUsers_IdentityUserId",
            column: x => x.IdentityUserId,
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    });

// ✅ Role column added to Clientes
migrationBuilder.AddColumn<int>(
    name: "Role",
    table: "Clientes",
    type: "int",
    nullable: false,
    defaultValue: 0);

// ✅ Índices
migrationBuilder.CreateIndex(
    name: "IX_RefreshTokens_Token",
    table: "RefreshTokens",
    column: "Token",
    unique: true);

migrationBuilder.CreateIndex(
    name: "IX_RefreshTokens_IdentityUserId_Revogado",
    table: "RefreshTokens",
    columns: new[] { "IdentityUserId", "Revogado" });
```

#### PASSO 6: Aplicar migration ao banco

```bash
dotnet-ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"
```

**Saída esperada:**
```
Build started...
Build succeeded.
info: Microsoft.EntityFrameworkCore.Infrastructure[10403]
      Entity Framework Core 8.x.x initialized...
info: Microsoft.EntityFrameworkCore.Database.Command[20101]
      Executed DbCommand (XXXms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      CREATE TABLE [RefreshTokens] ...
info: Microsoft.EntityFrameworkCore.Database.Command[20101]
      Executed DbCommand (XXXms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      ALTER TABLE [Clientes] ADD [Role] ...
```

#### PASSO 7: Verificação final

**Via SQL Server Management Studio:**

```sql
-- 1. Verificar tabela RefreshTokens
SELECT * FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_NAME = 'RefreshTokens'

-- ✅ Deve retornar 1 linha

-- 2. Verificar colunas
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'RefreshTokens'

-- ✅ Deve ter 9 colunas com tipos corretos

-- 3. Verificar Foreign Key
SELECT * FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
WHERE TABLE_NAME = 'RefreshTokens' 
  AND CONSTRAINT_NAME LIKE '%FK%'

-- ✅ Deve ter 1 FK para AspNetUsers

-- 4. Verificar coluna Role em Clientes
SELECT COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Clientes' AND COLUMN_NAME = 'Role'

-- ✅ Deve retornar: Role, int
```

---

## 🚨 TROUBLESHOOTING (Se der erro)

### ❌ Erro 1: "An error was generated for warning 'PendingModelChangesWarning'"

**Causa**: Há mudanças não capturadas em migrations

**Solução:**
```bash
# 1. Remove migration
dotnet-ef migrations remove --force

# 2. Cria novo
dotnet-ef migrations add AULA02_InitialMigration ...

# 3. Tenta update
dotnet-ef database update ...
```

### ❌ Erro 2: "Column 'AspNetUsers.Id' is not the same length or scale"

**Causa**: IdentityUserId não é `nvarchar(128)`

**Solução**: Verificar `RefreshTokenConfiguration.cs`:

```csharp
builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(128);  // ✅ DEVE ter isso
```

### ❌ Erro 3: "Could not execute because the specified command or file was not found"

**Causa**: EF Core CLI não instalado

**Solução:**
```bash
dotnet tool install --global dotnet-ef
```

### ❌ Erro 4: "Unable to resolve service for type 'IAutenticacaoService'"

**Causa**: Program.cs não registrou o serviço

**Solução**: Verificar se adicionou a linha no PASSO 13:

```csharp
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();
```

### ❌ Erro 5: "Connection string 'DefaultConnection' not found"

**Causa**: appsettings.json não tem connection string

**Solução**: Adicionar em `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexusEcommerce_Usuario;Trusted_Connection=true;TrustServerCertificate=true"
  },
  "JwtSettings": {
    "SecretKey": "sua-chave-secreta-super-segura-minimo-32-caracteres",
    "ExpiracaoEmMinutos": 60,
    "Issuer": "NexusEcommerce",
    "Audience": "NexusEcommerceUsers"
  },
  "Logging": { ... }
}
```

---

## 📋 CHECKLIST FINAL

- [ ] PASSO 13: `IAutenticacaoService` registrado em `Program.cs`
- [ ] Build sem erros (`dotnet build`)
- [ ] EF Core CLI instalado (`dotnet-ef --version`)
- [ ] Connection string em `appsettings.json`
- [ ] Migration criada (`AULA02_InitialMigration.cs`)
- [ ] Arquivo de migration tem 9 colunas em RefreshTokens
- [ ] IdentityUserId é `nvarchar(128)` ✅
- [ ] Role adicionada em Clientes ✅
- [ ] Índices criados (Token UNIQUE, IdentityUserId+Revogado) ✅
- [ ] `dotnet-ef database update` executado com sucesso
- [ ] Tabelas verificadas via SQL Server Management Studio ✅

---

## ✅ RESULTADO ESPERADO

### Banco de dados terá:

```
AspNetUsers (Identity padrão)
├── Id (PK, nvarchar(450))
├── UserName
├── Email
└── ...

AspNetRoles (Identity padrão)
└── ...

Clientes (Nosso modelo)
├── Id (PK, uniqueidentifier)
├── IdentityId (FK para AspNetUsers)
├── NomeCompleto
├── Cpf
├── Email
├── Role (✨ NOVO) - int, default 0 (Cliente)
├── Cep
└── ...

RefreshTokens (✨ NOVO)
├── Id (PK, uniqueidentifier, NEWID())
├── IdentityUserId (FK para AspNetUsers, nvarchar(128))
├── Token (UNIQUE, nvarchar(500))
├── CriadoEm (datetime2, GETUTCDATE())
├── ExpiraEm (datetime2)
├── Revogado (bit, default false)
├── RevogadoEm (datetime2, nullable)
├── IpOrigem (nvarchar(45), nullable)
└── UserAgent (nvarchar(500), nullable)

Índices:
├── IX_RefreshTokens_Token (UNIQUE)
├── IX_RefreshTokens_IdentityUserId_Revogado (COMPOSITE)
├── IX_RefreshTokens_CriadoEm
├── IX_RefreshTokens_ExpiraEm
└── IX_Clientes_IdentityId_Unico
```

---

## 🎓 PARA ENSINAR AOS ALUNOS

### Slide 1: O que é Migration?

> "Migration é um arquivo C# que descreve mudanças no banco de dados. Quando você muda o modelo (adiciona coluna, tabela, etc), você cria uma migration que gera o SQL automaticamente."

### Slide 2: Por que migrations?

```
❌ Sem migrations:
- Alterar banco manualmente (SQL scripts)
- Colega não sabe que teve mudança
- Outro ambiente fica desatualizado
- Impossível voltar para versão anterior

✅ Com migrations:
- Mudança fica versionada no Git
- Todos colegas podem replicar
- Funciona igual em qualquer ambiente
- Pode fazer rollback (ef database update -1)
```

### Slide 3: Ciclo de migrations

```
1. Fazer mudança no código C#
   Cliente.cs: public UserRole Role { get; set; }

2. Criar migration (gera arquivo)
   dotnet-ef migrations add AddRoleToClientes

3. Revisar arquivo gerado
   ✅ AddColumn [Role] ...
   ✅ CreateTable [RefreshTokens] ...

4. Aplicar ao banco
   dotnet-ef database update

5. Banco atualizado! ✅
```

### Slide 4: Estrutura do arquivo de migration

```csharp
public partial class AULA02_InitialMigration : Migration
{
    // ✅ APLICAR mudanças
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // CreateTable, AddColumn, CreateIndex, etc
    }

    // ↩️ DESFAZER mudanças
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // DropTable, DropColumn, etc
        // Reverso do Up()
    }
}
```

---

## 📚 RESUMO COMPLETO PASSOS 13-14

| Passo | O quê | Onde | Comando/Ação |
|-------|-------|------|-------------|
| **13** | Registrar IAutenticacaoService | `Program.cs` linha ~42 | `builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();` |
| **14a** | Criar migration | Terminal | `dotnet-ef migrations add AULA02_InitialMigration --output-dir Migrations` |
| **14b** | Validar arquivo | `Migrations/20260414XXXXXX_AULA02_InitialMigration.cs` | Verificar Up() com RefreshTokens + Role |
| **14c** | Aplicar ao banco | Terminal | `dotnet-ef database update` |
| **14d** | Verificar tabelas | SQL Server | Confirmar RefreshTokens + Role em Clientes |

