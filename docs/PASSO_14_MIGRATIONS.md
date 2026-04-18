# 📊 PASSO 14: Database Migrations - RefreshToken e Alterações

## 📋 Resumo

Criação das migrations do Entity Framework Core para aplicar as alterações do esquema de banco de dados. As migrations rastreiam e aplicam mudanças no banco, permitindo versionamento e controle de alterações.

---

## 🎯 Objetivos

1. ✅ Criar migration para a tabela `RefreshTokens`
2. ✅ Aplicar alterações no schema de `Clientes` (adicionar coluna `Role`)
3. ✅ Aplicar índices e relacionamentos
4. ✅ Atualizar banco de dados
5. ✅ Validar alterações

---

## 🔑 Conceitos de Migrations

### O que são Migrations?

Migrations são **versões do schema de banco de dados** rastreadas em código. Cada migration é um snapshot do estado do banco.

```csharp
// Migration gerada automaticamente pelo EF Core
public partial class AULA02_AddRefreshToken : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Criar tabelas, colunas, índices, relacionamentos
        // Este código APLICA a mudança
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Desfazer: remover tabelas, colunas, etc
        // Este código REVERTE a mudança
    }
}
```

### Por que Migrations?

```
❌ SEM Migrations (problema):
   - Alterar banco manualmente (SQL scripts)
   - Difícil rastrear mudanças
   - Impossível reverter em produção
   - Caos em equipes

✅ COM Migrations (solução):
   - Alterar via código C# (DbContext, Configurations)
   - EF Core gera SQL automaticamente
   - Histórico completo de mudanças
   - Reverter facilmente (Down migration)
   - Ideal para DevOps e deployment automático
```

### Fluxo de Migrations

```
1. Você altera DbContext ou Configurations
   ↓
2. Executa: dotnet ef migrations add NOME_DA_MIGRATION
   ↓
3. EF Core gera arquivo Migration_YYYYMMDDHHMMSS_NOME_DA_MIGRATION.cs
   ↓
4. Você revisa o código SQL gerado
   ↓
5. Executa: dotnet ef database update
   ↓
6. EF Core executa método Up() da migration
   ↓
7. Banco de dados é alterado
   ↓
8. Tabela __EFMigrationsHistory registra que a migration foi aplicada
```

---

## 🔄 Alterações Rastreadas

### Novas Tabelas
- ✅ `RefreshTokens` (PASSO 10 - RefreshTokenConfiguration)

### Novas Colunas
- ✅ `Clientes.Role` (PASSO 11 - ClienteConfiguration com HasConversion<int>())

### Novos Índices
- ✅ Índice UNIQUE em `RefreshTokens.Token`
- ✅ Índices em `RefreshTokens.CriadoEm`, `ExpiraEm`
- ✅ Índice composto em `(IdentityUserId, Revogado)`

### Novos Relacionamentos
- ✅ Foreign Key: `RefreshTokens.IdentityUserId` → `AspNetUsers.Id` (Cascade Delete)

---

## 🛠️ Processo de Migration

### Pré-requisitos

```bash
# 1. Entity Framework CLI instalado
dotnet tool list -g | grep "dotnet-ef"
# Se não estiver instalado:
dotnet tool install --global dotnet-ef

# 2. SQL Server rodando (LocalDB)
# Verifique: sqllocaldb info

# 3. Connection String configurada
# Arquivo: appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexusEcommerce_Usuario;Trusted_Connection=true;"
  }
}

# 4. Nenhuma migration anterior aplicada (primeiro PASSO 14)
# Você pode verificar: dotnet ef migrations list
```

### Passo 1: Adicionar Migration

```bash
# Navegar para pasta do projeto API
cd "src/NexusEcommerce.Usuario.API"

# Executar comando para gerar migration
dotnet ef migrations add AULA02_AddRefreshToken

# Opções:
# -o <pasta>          → Pasta de output (padrão: Migrations)
# --project <projeto> → Projeto com DbContext (se em outro projeto)
# --startup-project   → Projeto startup (API)
```

**Resultado esperado:**
```
Build iniciado...
Build concluído.
A migration 'AULA02_AddRefreshToken' foi adicionada com sucesso.
```

**Arquivo gerado:**
```
src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/
  ├── YYYYMMDD_HHMMSS_AULA02_AddRefreshToken.cs (classe main)
  ├── YYYYMMDD_HHMMSS_AULA02_AddRefreshToken.Designer.cs (snapshot)
  └── ApplicationDbContextModelSnapshot.cs (atualizado)
```

### Passo 2: Revisar SQL Gerado

```csharp
// Arquivo gerado: 20250413163245_AULA02_AddRefreshToken.cs

public partial class AULA02_AddRefreshToken : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // ✅ Adicionar coluna Role à tabela Clientes
        migrationBuilder.AddColumn<int>(
            name: "Role",
            table: "Clientes",
            type: "int",
            nullable: false,
            defaultValue: 0);  // Padrão: Cliente (0)

        // ✅ Criar tabela RefreshTokens
        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IdentityUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Token = table.Column<string>(type: "nvarchar(500)", nullable: false),
                CriadoEm = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                ExpiraEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                Revogado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                RevogadoEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                IpOrigem = table.Column<string>(type: "nvarchar(45)", nullable: true),
                UserAgent = table.Column<string>(type: "nvarchar(500)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);

                // Foreign Key com Cascade Delete
                table.ForeignKey(
                    name: "FK_RefreshTokens_AspNetUsers_IdentityUserId",
                    column: x => x.IdentityUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        // ✅ Criar índices
        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_Token",
            table: "RefreshTokens",
            column: "Token",
            unique: true);  // UNIQUE: cada token é único

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_CriadoEm",
            table: "RefreshTokens",
            column: "CriadoEm");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_ExpiraEm",
            table: "RefreshTokens",
            column: "ExpiraEm");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_IdentityUserId_Revogado",
            table: "RefreshTokens",
            columns: new[] { "IdentityUserId", "Revogado" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Reverter alterações (se necessário)
        migrationBuilder.DropTable(name: "RefreshTokens");
        migrationBuilder.DropColumn(name: "Role", table: "Clientes");
    }
}
```

### Passo 3: Aplicar Migration ao Banco

```bash
# Atualizar banco de dados com a migration
dotnet ef database update

# Resultado esperado:
# Build iniciado...
# Build concluído.
# Aplicando a migration 'AULA02_AddRefreshToken'.
# Banco de dados atualizado com sucesso.
```

**O que acontece:**
1. EF Core conecta ao banco
2. Verifica tabela `__EFMigrationsHistory`
3. Executa migrations pendentes (up)
4. Registra migrations aplicadas
5. Banco está atualizado!

### Passo 4: Verificar Alterações

```bash
# Listar migrations
dotnet ef migrations list

# Resultado esperado:
# AULA02_AddRefreshToken (Pending) ← Aplicada!
```

**Verificar no SQL Server Management Studio:**

```sql
-- 1. Tabela RefreshTokens foi criada
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_NAME = 'RefreshTokens'

-- 2. Coluna Role foi adicionada a Clientes
SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Clientes' AND COLUMN_NAME = 'Role'

-- 3. Índices foram criados
SELECT INDEX_NAME FROM sys.indexes 
WHERE object_id = OBJECT_ID('dbo.RefreshTokens')

-- 4. Foreign Key existe
SELECT NAME FROM sys.foreign_keys 
WHERE parent_object_id = OBJECT_ID('dbo.RefreshTokens')
```

---

## 🚨 Troubleshooting

### Erro: "The connection string is missing"

```bash
# Solução: Especificar connection string explicitamente
dotnet ef database update --connection "Server=(localdb)\\mssqllocaldb;Database=NexusEcommerce_Usuario;Trusted_Connection=true;"

# Ou adicionar em appsettings.json
```

### Erro: "Unable to resolve service for type"

```bash
# Solução: Estar no projeto API (onde Program.cs está)
cd "src/NexusEcommerce.Usuario.API"

# Ou especificar projeto explicitamente
dotnet ef migrations add NOME --project src/NexusEcommerce.Usuario.Infrastructure
```

### Erro: "The entity type 'RefreshToken' requires a primary key"

```bash
# Solução: Certificar que RefreshToken.cs tem [Key]
[Key]
public Guid Id { get; set; }
```

### Erro: "An error occurred while accessing the Microsoft.EntityFrameworkCore.Migrations..."

```bash
# Solução: Limpar migrations e regenerar
1. Deletar arquivo Migration_YYYYMMDD_AddRefreshToken.cs
2. Executar: dotnet ef database update 0  (reverter para initial)
3. Executar: dotnet ef migrations add AULA02_AddRefreshToken
4. Executar: dotnet ef database update
```

---

## 📋 Checklist de Validação

```bash
# 1. ✅ Build sem erros
dotnet build

# 2. ✅ Migration foi gerada
# Arquivo existe: src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/YYYYMMDD_HHMMSS_AULA02_AddRefreshToken.cs

# 3. ✅ Migration foi aplicada
dotnet ef database update

# 4. ✅ Tabela RefreshTokens existe
# SELECT COUNT(*) FROM RefreshTokens  → 0 registros (tabela vazia)

# 5. ✅ Coluna Role existe em Clientes
# SELECT COUNT(*) FROM Clientes WHERE Role = 0  → Todos com Role = 0

# 6. ✅ Índices criados
# Verificar em SQL Server Management Studio

# 7. ✅ Foreign Key criada
# FK_RefreshTokens_AspNetUsers_IdentityUserId
```

---

## 🔄 Reverter Migration (se necessário)

```bash
# Reverter última migration
dotnet ef database update 0

# Deletar arquivo de migration
# rm src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/YYYYMMDD_HHMMSS_AULA02_AddRefreshToken.cs

# Regenerar se necessário
dotnet ef migrations add AULA02_AddRefreshToken
```

---

## 📚 Referências

- **ApplicationDbContext**: `src/NexusEcommerce.Usuario.Infrastructure/Data/ApplicationDbContext.cs`
- **RefreshToken Entity**: `src/NexusEcommerce.Usuario.Domain/Entities/RefreshToken.cs`
- **RefreshTokenConfiguration**: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/RefreshTokenConfiguration.cs`
- **ClienteConfiguration**: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs`

---

## ✅ Próximos Passos

Após PASSO 14:
- ✅ Banco de dados atualizado
- ✅ Tabela RefreshTokens criada
- ✅ Coluna Role adicionada a Clientes
- ✅ Índices e relacionamentos aplicados
- ⏳ **PASSO 15**: Testes de Integração
- ⏳ **PASSO 16**: Documentação e Review
