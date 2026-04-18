# 💾 PASSO 14: Database Migrations - Adicionar Tabela RefreshTokens

## 📋 Resumo

Criação de migrations do Entity Framework Core para materializar as alterações no modelo de dados. Este passo cria a tabela `RefreshTokens` e adiciona a coluna `Role` à tabela `Clientes`.

---

## 🎯 Objetivos

1. ✅ Criar migration AULA02_AddRefreshTokensAndClientRole
2. ✅ Adicionar tabela `RefreshTokens` com todas as colunas
3. ✅ Adicionar coluna `Role` à tabela `Clientes`
4. ✅ Criar índices para performance
5. ✅ Aplicar migration ao banco de dados

---

## 📊 Alterações no Banco de Dados

### 1. **Nova Tabela: RefreshTokens**

```sql
CREATE TABLE [RefreshTokens] (
    [Id] UNIQUEIDENTIFIER NOT NULL DEFAULT (NEWID()),
    [IdentityUserId] NVARCHAR(450) NOT NULL,
    [Token] NVARCHAR(500) NOT NULL,
    [CriadoEm] DATETIME2 NOT NULL DEFAULT (GETUTCDATE()),
    [ExpiraEm] DATETIME2 NOT NULL,
    [RevogadoEm] DATETIME2 NULL,
    [Revogado] BIT NOT NULL DEFAULT (0),
    [IpOrigem] NVARCHAR(45) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefreshTokens_AspNetUsers_IdentityUserId] 
        FOREIGN KEY ([IdentityUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Índices para performance
CREATE UNIQUE INDEX [IX_RefreshTokens_Token] ON [RefreshTokens] ([Token]);
CREATE INDEX [IX_RefreshTokens_CriadoEm] ON [RefreshTokens] ([CriadoEm]);
CREATE INDEX [IX_RefreshTokens_ExpiraEm] ON [RefreshTokens] ([ExpiraEm]);
CREATE INDEX [IX_RefreshTokens_IdentityUserId_Revogado] 
    ON [RefreshTokens] ([IdentityUserId], [Revogado]);
```

### 2. **Nova Coluna: Role em Clientes**

```sql
ALTER TABLE [Clientes]
ADD [Role] INT NOT NULL DEFAULT 0;

-- Role mapping:
-- 0 = Cliente (padrão)
-- 1 = Moderador
-- 2 = Administrador
```

---

## 🔧 Comandos EF Core

### Passo 1: Criar Migration

```bash
# Navegar até o diretório do projeto API
cd src/NexusEcommerce.Usuario.API

# Criar migration com nome descritivo
dotnet ef migrations add AULA02_AddRefreshTokensAndClientRole \
    -p ../NexusEcommerce.Usuario.Infrastructure \
    -s .

# Ou de forma mais simples:
dotnet ef migrations add AULA02_AddRefreshTokensAndClientRole
```

**O que acontece:**
1. ✅ EF Core analisa o modelo de dados (DbContext, entidades)
2. ✅ Compara com a migration anterior (se houver)
3. ✅ Gera arquivo C# com as alterações SQL
4. ✅ Cria arquivo na pasta `Migrations/`

### Passo 2: Aplicar Migration ao Banco

```bash
# Aplicar todas as migrations não aplicadas
dotnet ef database update \
    -p ../NexusEcommerce.Usuario.Infrastructure \
    -s .

# Ou de forma mais simples:
dotnet ef database update
```

**O que acontece:**
1. ✅ EF Core verifica qual é a migration atual no banco
2. ✅ Aplica todas as migrations posteriores
3. ✅ Executa SQL no banco (criar tabelas, colunas, índices)
4. ✅ Registra na tabela `__EFMigrationsHistory`

---

## 📂 Estrutura de Migrations

Após criar a migration, o arquivo será criado em:

```
src/NexusEcommerce.Usuario.Infrastructure/
├── Migrations/
│   ├── 20240101120000_InitialCreate.cs      (migration anterior)
│   ├── 20240102150000_AddRefreshTokens.cs   (NOVA - PASSO 14)
│   ├── 20240102150000_AddRefreshTokens.Designer.cs
│   └── ApplicationDbContextModelSnapshot.cs (atualizado)
```

---

## 💾 Arquivo Migration Esperado

O arquivo criado (`20240XX_AULA02_AddRefreshTokensAndClientRole.cs`) terá esta estrutura:

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusEcommerce.Usuario.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AULA02AddRefreshTokensAndClientRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ALTERAÇÃO 1: Adicionar coluna Role a Clientes
            migrationBuilder.AddColumn<int>(
                name: "Role",
                table: "Clientes",
                type: "int",
                nullable: false,
                defaultValue: 0);  // Cliente = 0

            // ALTERAÇÃO 2: Criar tabela RefreshTokens
            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                    IdentityUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(500)", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    ExpiraEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevogadoEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Revogado = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IpOrigem = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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

            // ALTERAÇÃO 3: Criar índices para performance
            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_Token",
                table: "RefreshTokens",
                column: "Token",
                unique: true);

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reverter alterações (se usar dotnet ef migrations remove ou database rollback)
            
            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "Clientes");
        }
    }
}
```

---

## ✅ Verificação Pós-Migration

### 1. **Tabela RefreshTokens Criada**

```bash
# Verificar tabelas no SQL Server Management Studio (SSMS) ou Azure Data Studio
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'RefreshTokens'

-- Resultado esperado:
-- RefreshTokens (com 9 colunas)
```

### 2. **Coluna Role em Clientes**

```bash
SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Clientes' AND COLUMN_NAME = 'Role'

-- Resultado esperado:
-- Role | int
```

### 3. **Índices Criados**

```bash
SELECT INDEX_NAME FROM sys.indexes 
WHERE OBJECT_ID = OBJECT_ID('RefreshTokens')

-- Resultados esperados:
-- PK_RefreshTokens
-- IX_RefreshTokens_Token
-- IX_RefreshTokens_CriadoEm
-- IX_RefreshTokens_ExpiraEm
-- IX_RefreshTokens_IdentityUserId_Revogado
```

### 4. **Foreign Key Validada**

```bash
SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS
WHERE CONSTRAINT_NAME LIKE '%RefreshTokens%'

-- Resultado esperado:
-- FK_RefreshTokens_AspNetUsers_IdentityUserId
```

---

## 🔄 Fluxo Completo de Migrations

```
1. Adicionar entidade/propriedade ao DbContext
   ↓
2. Executar: dotnet ef migrations add <Nome>
   ↓
3. EF Core gera arquivo C# com SQL
   ↓
4. Revisar arquivo se necessário
   ↓
5. Executar: dotnet ef database update
   ↓
6. SQL é executado no banco
   ↓
7. Tabelas/colunas/índices criadas
   ↓
8. __EFMigrationsHistory atualizado
   ↓
9. Aplicação pronta para usar novos dados
```

---

## 🐛 Troubleshooting

### Erro: "The specified module could not be found"

```bash
# Causa: Entity Framework Core CLI não instalado
# Solução:
dotnet tool install --global dotnet-ef
```

### Erro: "Could not find file appsettings.json"

```bash
# Causa: Executou comando do diretório errado
# Solução: Navegar até pasta API ou especificar -s
cd src/NexusEcommerce.Usuario.API
dotnet ef migrations add AULA02_AddRefreshTokensAndClientRole
```

### Erro: "An error occurred while using the connection"

```bash
# Causa: Connection string incorreta no appsettings.json
# Solução: Verificar DefaultConnection em appsettings.json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=nexus_usuario_db;Trusted_Connection=true;"
}
```

---

## 📚 Referências

- **DbContext**: `src/NexusEcommerce.Usuario.Infrastructure/Data/ApplicationDbContext.cs`
- **Configurations**: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/`
- **RefreshToken Entity**: `src/NexusEcommerce.Usuario.Domain/Entities/RefreshToken.cs`
- **Cliente Entity**: `src/NexusEcommerce.Usuario.Domain/Entities/Cliente.cs`

---

## ⏭️ Próximos Passos

### ✅ PASSO 14 Completo

Após executar migrations:
- ✅ Tabela RefreshTokens criada
- ✅ Coluna Role adicionada a Clientes
- ✅ Índices criados
- ✅ Foreign keys estabelecidas
- ✅ Banco sincronizado com modelo C#

### 🔄 PASSO 15 (Próximo)

Testes de integração para validar:
- ✅ Login gerando tokens
- ✅ Refresh renovando JWT
- ✅ Logout revogando token
- ✅ Listar usuários com paginação
- ✅ Atribuir roles funcionando

---

## ✅ Checklist

- [ ] EF Core CLI instalado (dotnet-ef)
- [ ] Migration criada com sucesso
- [ ] Banco atualizado (dotnet ef database update)
- [ ] RefreshTokens table verificada
- [ ] Role column em Clientes verificada
- [ ] Índices criados no banco
- [ ] Sem erros de compilação
- [ ] Sem erros ao atualizar banco
