# 🗄️ PASSO 14: DATABASE MIGRATIONS - GUIA COMPLETO PASSO A PASSO

## 📋 Problema Identificado

Você está tendo erro ao executar migrations devido a:
1. **Múltiplas pastas de migrations** (`/Data/Migrations` e `/Migrations`)
2. **Snapshots conflitantes**
3. **Tipo de dados incompatível** entre `IdentityUserId` e `AspNetUsers.Id`

---

## 🎯 SOLUÇÃO COMPLETA

### FASE 1: LIMPEZA E RESET

#### Passo 1.1: Verificar estado atual do banco

```powershell
# Abra PowerShell e navegue até a raiz do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Verifique quais migrations estão pendentes
dotnet-ef migrations list --project "src/NexusEcommerce.Usuario.Infrastructure" --startup-project "src/NexusEcommerce.Usuario.API"
```

**Resultado esperado:**
```
Build started...
Build succeeded.
(Pending)  20260413074720_InitialCreate
```

Ou pode estar vazio se ainda não tiver aplicado nada.

---

#### Passo 1.2: REMOVER TODAS AS MIGRATIONS (Clean Slate)

**⚠️ APENAS SE ESTÁ EM DESENVOLVIMENTO - NUNCA EM PRODUÇÃO!**

```powershell
# Remove o arquivo de snapshot (força reset total)
Remove-Item "src\NexusEcommerce.Usuario.Infrastructure\Data\Migrations\ApplicationDbContextModelSnapshot.cs" -Force -ErrorAction SilentlyContinue

# Remove todos os arquivos de migration
Remove-Item "src\NexusEcommerce.Usuario.Infrastructure\Data\Migrations\*.cs" -Force -ErrorAction SilentlyContinue

# Remove a pasta Migrations se existir
Remove-Item "src\NexusEcommerce.Usuario.Infrastructure\Migrations" -Recurse -Force -ErrorAction SilentlyContinue

# Verifica se não há mais nada
Get-ChildItem "src\NexusEcommerce.Usuario.Infrastructure" -Filter "*Migration*" -Recurse
```

**Resultado esperado:** Nenhum arquivo encontrado

---

#### Passo 1.3: LIMPAR BANCO DE DADOS (LocalDB)

```powershell
# Opção A: Deletar banco via SQL Server Management Studio
# - Abra SQL Server Management Studio
# - Conecte a: (localdb)\mssqllocaldb
# - Clique direito em "NexusEcommerce" → Delete
# - Confirme "Drop existing connections"

# Opção B: Via PowerShell (SQL Server Express)
sqlcmd -S "(localdb)\mssqllocaldb" -Q "DROP DATABASE [NexusEcommerce]" -E
```

**Resultado esperado:** Banco deletado

---

### FASE 2: CRIAR MIGRATION DO ZERO

#### Passo 2.1: Fazer build para validar sem erros

```powershell
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Build completo
dotnet build

# Resultado esperado: "Build succeeded"
```

Se houver erro, corrija antes de continuar!

---

#### Passo 2.2: Criar primeira migration

```powershell
# Este comando:
# 1. Analisa ApplicationDbContext
# 2. Compara com banco (vazio)
# 3. Cria arquivo de migration em: src/NexusEcommerce.Usuario.Infrastructure/Migrations/

dotnet-ef migrations add AULA02_InitialCreate `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"
```

**Resultado esperado:**
```
Build started...
Build succeeded.
Done. To undo this action, use 'ef migrations remove'
```

**Pasta criada:**
```
src/NexusEcommerce.Usuario.Infrastructure/
└── Migrations/
    ├── 20260414XXXXXX_AULA02_InitialCreate.cs         ← Migration UP/DOWN
    ├── 20260414XXXXXX_AULA02_InitialCreate.Designer.cs ← Metadados
    └── ApplicationDbContextModelSnapshot.cs            ← Snapshot do modelo
```

---

#### Passo 2.3: Validar arquivo de migration gerado

```powershell
# Abre o arquivo em VS Code para inspecionar
code "src\NexusEcommerce.Usuario.Infrastructure\Migrations\*.cs"
```

**Procure por essas partes:**

✅ **Tabela AspNetUsers com Id como nvarchar(450):**
```csharp
Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
```

✅ **Tabela RefreshTokens:**
```csharp
migrationBuilder.CreateTable(
    name: "RefreshTokens",
    columns: table => new
    {
        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
        IdentityUserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
        // ... resto das colunas
    }
);
```

✅ **Foreign Key com IdentityUserId:**
```csharp
table.ForeignKey(
    name: "FK_RefreshTokens_AspNetUsers_IdentityUserId",
    column: x => x.IdentityUserId,
    principalTable: "AspNetUsers",
    principalColumn: "Id",
    onDelete: ReferentialAction.Cascade);
```

✅ **Índices:**
```csharp
migrationBuilder.CreateIndex(
    name: "IX_RefreshTokens_Token",
    table: "RefreshTokens",
    column: "Token",
    unique: true);
```

**Se tudo estiver correto, continue para a próxima etapa.**

---

### FASE 3: APLICAR MIGRATION AO BANCO

#### Passo 3.1: Executar migration (UPDATE DATABASE)

```powershell
# Este comando:
# 1. Executa arquivo da migration
# 2. Cria tabelas no banco
# 3. Marca migration como "Applied" em __EFMigrationsHistory

dotnet-ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"
```

**Resultado esperado:**
```
Build started...
Build succeeded.
Applying migration '20260414XXXXXX_AULA02_InitialCreate'
Done.
```

---

#### Passo 3.2: Verificar no SQL Server Management Studio

```sql
-- Abra SQL Server Management Studio
-- Conecte a: (localdb)\mssqllocaldb
-- Selecione banco: NexusEcommerce

-- Verifique se tabelas foram criadas
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'

-- Resultado esperado:
-- AspNetRoles
-- AspNetUsers
-- AspNetUserRoles
-- AspNetUserClaims
-- AspNetUserLogins
-- AspNetUserTokens
-- AspNetRoleClaims
-- Clientes
-- RefreshTokens
-- __EFMigrationsHistory
```

---

#### Passo 3.3: Verificar coluna Role em Clientes

```sql
-- Verifique se a coluna Role existe
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE, COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Clientes'
ORDER BY ORDINAL_POSITION

-- Resultado esperado (Role deve estar na lista):
-- Id (uniqueidentifier, NO)
-- IdentityId (nvarchar, NO)
-- NomeCompleto (varchar, NO)
-- Cpf (varchar, NO)
-- Email (varchar, NO)
-- Role (int, NO, DEFAULT: 0)  ← Aqui!
-- ...
```

---

#### Passo 3.4: Verificar estrutura de RefreshTokens

```sql
-- Verifique coluna IdentityUserId (deve ser nvarchar(128))
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'RefreshTokens'
ORDER BY ORDINAL_POSITION

-- Resultado esperado:
-- Id (uniqueidentifier, NULL, NO)
-- IdentityUserId (nvarchar, 128, NO)  ← Deve ser 128!
-- Token (nvarchar, 500, NO)
-- CriadoEm (datetime2, NULL, NO)
-- ExpiraEm (datetime2, NULL, NO)
-- Revogado (bit, NULL, NO)
-- RevogadoEm (datetime2, NULL, YES)
-- IpOrigem (nvarchar, 45, YES)
-- UserAgent (nvarchar, 500, YES)
```

---

#### Passo 3.5: Verificar Foreign Key

```sql
-- Verifique se FK foi criado corretamente
SELECT 
    FK_Table = OBJECT_NAME(fk.parent_object_id),
    FK_Column = c.name,
    PK_Table = OBJECT_NAME(fk.referenced_object_id),
    PK_Column = c2.name
FROM sys.foreign_keys fk
INNER JOIN sys.columns c ON fk.parent_object_id = c.object_id AND fk.parent_column_id = c.column_id
INNER JOIN sys.columns c2 ON fk.referenced_object_id = c2.object_id AND fk.referenced_column_id = c2.column_id
WHERE OBJECT_NAME(fk.parent_object_id) = 'RefreshTokens'

-- Resultado esperado:
-- FK_RefreshTokens_AspNetUsers_IdentityUserId
-- RefreshTokens.IdentityUserId → AspNetUsers.Id
```

---

#### Passo 3.6: Verificar Índices

```sql
-- Verifique se índices foram criados
SELECT 
    i.name AS IndexName,
    COL_NAME(ic.object_id, ic.column_id) AS ColumnName,
    i.is_unique
FROM sys.indexes i
INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
WHERE OBJECT_NAME(i.object_id) = 'RefreshTokens'

-- Resultado esperado:
-- IX_RefreshTokens_Token (Token, unique: 1)
-- IX_RefreshTokens_CriadoEm (CriadoEm, unique: 0)
-- IX_RefreshTokens_ExpiraEm (ExpiraEm, unique: 0)
-- IX_RefreshTokens_IdentityUserId_Revogado (IdentityUserId + Revogado, unique: 0)
```

---

### FASE 4: VALIDAÇÃO FINAL

#### Passo 4.1: Build sem erros

```powershell
dotnet build

# Resultado esperado: "Build succeeded"
```

---

#### Passo 4.2: Testes rápidos

```powershell
# Execute testes unitários (se houver)
dotnet test

# Resultado esperado: Tests passed
```

---

#### Passo 4.3: Verificar status de migrations

```powershell
# Lista todas as migrations (deve mostrar Applied, não Pending)
dotnet-ef migrations list `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# Resultado esperado:
# 20260414XXXXXX_AULA02_InitialCreate
# (Nenhum "Pending" indicado)
```

---

## 🚨 TROUBLESHOOTING - ERROS COMUNS

### Erro 1: "Columns participating in a foreign key relationship must be defined with the same length"

**Causa:** `IdentityUserId` em RefreshToken tem tamanho diferente de `Id` em AspNetUsers

**Solução:**
```csharp
// Em RefreshTokenConfiguration.cs - Verificar:
builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(128);  // ← DEVE ser 128!
```

**AspNetUsers.Id sempre é nvarchar(450)** criado pela Identity

---

### Erro 2: "Could not execute because the specified command or file was not found"

**Causa:** dotnet-ef CLI não instalado

**Solução:**
```powershell
# Instalar EF Core CLI globalmente
dotnet tool install --global dotnet-ef

# Ou atualizar se já tiver
dotnet tool update --global dotnet-ef
```

---

### Erro 3: "The model for context has pending changes"

**Causa:** Há mudanças no modelo que não foram migradas

**Solução:**
```powershell
# Crie migration com novo nome
dotnet-ef migrations add AULA02_PendingChanges `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# Então aplique
dotnet-ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"
```

---

### Erro 4: "Could not create constraint or index"

**Causa:** Tipo de dados incompatível na FK

**Solução:** Verifique no SSMS:
```sql
-- IdentityUserId deve ser nvarchar(128)
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'RefreshTokens'
```

---

### Erro 5: Database.Update() not found

**Causa:** 
- Não instalou dotnet-ef
- Ou está usando `dotnet ef` mas deveria usar `dotnet-ef`

**Solução:**
```powershell
# Use SEMPRE dotnet-ef (com hífen)
# Não use: dotnet ef database update

# Use isto:
dotnet-ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"
```

---

## ✅ CHECKLIST DE CONCLUSÃO

- [ ] Banco de dados deletado (clean slate)
- [ ] Build sem erros
- [ ] Migration criada com sucesso
- [ ] Migration aplicada com `database update`
- [ ] Tabela `RefreshTokens` existe no banco
- [ ] Tabela `Clientes` tem coluna `Role`
- [ ] Foreign Key entre RefreshTokens e AspNetUsers criada
- [ ] Índices criados em Token, CriadoEm, ExpiraEm
- [ ] SQL Server Management Studio confirma todas as tabelas
- [ ] `dotnet-ef migrations list` mostra migration como Applied
- [ ] Build ainda sem erros após migration

---

## 📚 REFERÊNCIAS

**Arquivos do Projeto:**
- `src/NexusEcommerce.Usuario.Infrastructure/Data/ApplicationDbContext.cs`
- `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/RefreshTokenConfiguration.cs`
- `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs`
- `src/NexusEcommerce.Usuario.Domain/Entities/RefreshToken.cs`

**Documentação EF Core:**
- https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/
- https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying

---

## 🎯 PRÓXIMO PASSO

Após completar PASSO 14:
- ✅ PASSO 15: Testes de Integração
- ✅ PASSO 16: Documentação Final

