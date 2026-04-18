# 📚 PASSO 14 - MIGRATIONS (VERSÃO FINAL - FUNCIONANDO)

## 🎯 Objetivo
Criar e aplicar migrations do Entity Framework Core para criar o banco de dados com as tabelas de autenticação (AspNetUsers, Clientes, RefreshTokens).

---

## ✅ O que foi feito (PASSOS 1-13)

| Passo | O Quê | Status |
|-------|-------|--------|
| 1-7 | Domain Layer (Enums, Entities, Interfaces, DTOs) | ✅ |
| 8-9 | Services (TokenService, AutenticacaoService) | ✅ |
| 10-11 | EF Core Configurations (RefreshToken, Cliente) | ✅ |
| 12-13 | API Controller & DI Registration | ✅ |

---

## 🚀 PASSO 14 - MIGRATIONS (PASSO-A-PASSO QUE FUNCIONA)

### 📍 ETAPA 1: Preparar Ambiente

```powershell
# 1. Navegar para raiz do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# 2. Limpar build antigo
dotnet clean

# 3. Restaurar dependências
dotnet restore

# 4. Build limpo (DEVE SER 100% SUCESSO)
dotnet build

# Resultado esperado:
# Compilação com êxito.
# 0 Aviso(s)
# 0 Erro(s)
```

---

### 📍 ETAPA 2: Verificar EF Core CLI

```powershell
# Verificar se dotnet-ef está instalado
dotnet ef --version

# Resultado esperado:
# Entity Framework Core .NET Command-line Tools
# 10.0.5

# Se não estiver instalado:
# dotnet tool install --global dotnet-ef
```

---

### 📍 ETAPA 3: ⚠️ FIX CRÍTICO - Tamanho de FK

**PROBLEMA ENCONTRADO:**
```
RefreshTokenConfiguration estava usando HasMaxLength(128)
Mas AspNetUsers.Id é nvarchar(450)
Erro: FK mismatch - "Columns must be defined with same length"
```

**SOLUÇÃO:**
Editar `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/RefreshTokenConfiguration.cs`

Linha 87-89, MUDAR DE:
```csharp
// ❌ ERRADO
builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(128);  // ← ERRADO: AspNetUsers.Id é nvarchar(450)
```

PARA:
```csharp
// ✅ CORRETO
builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(450);  // ← CORRETO: Matches AspNetUsers.Id tamanho
```

---

### 📍 ETAPA 4: Criar Migration

```powershell
# Comando para criar migration
dotnet ef migrations add AULA02_InitialCreate `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# Resultado esperado:
# Build started...
# Build succeeded.
# Done. To undo this action, use 'ef migrations remove'

# ✅ Arquivo criado em:
# src/NexusEcommerce.Usuario.Infrastructure/Migrations/
#   └── 20260414HHMMSS_AULA02_InitialCreate.cs
#   └── ApplicationDbContextModelSnapshot.cs
```

---

### 📍 ETAPA 5: Verificar Migration Gerada

**Arquivo:** `src/NexusEcommerce.Usuario.Infrastructure/Migrations/20260414HHMMSS_AULA02_InitialCreate.cs`

**Procurar por:**

✅ **RefreshTokens table com IdentityUserId correto:**
```csharp
IdentityUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
//                                                           ↑ DEVE SER 450, não 128!
```

✅ **Todos os índices:**
- IX_RefreshTokens_Token (UNIQUE)
- IX_RefreshTokens_CriadoEm
- IX_RefreshTokens_ExpiraEm
- IX_RefreshTokens_IdentityUserId_Revogado

✅ **FK com DELETE CASCADE:**
```csharp
table.ForeignKey(
    name: "FK_RefreshTokens_AspNetUsers_IdentityUserId",
    column: x => x.IdentityUserId,
    principalTable: "AspNetUsers",
    principalColumn: "Id",
    onDelete: ReferentialAction.Cascade);
```

✅ **Clientes table com Role:**
```csharp
Role = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
//      ↑ INT com default 0 (Cliente)
```

Se tiver algum erro, remover e recriar:
```powershell
dotnet ef migrations remove --force
# (Depois recriar)
```

---

### 📍 ETAPA 6: Aplicar Migration ao Banco

```powershell
# Aplicar migration ao banco de dados
dotnet ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# Resultado esperado:
# Build started...
# Build succeeded.
# info: Microsoft.EntityFrameworkCore.Database.Command
#   Executed DbCommand (Xms) [...] CREATE TABLE [AspNetRoles]...
# info: Microsoft.EntityFrameworkCore.Database.Command
#   Executed DbCommand (Xms) [...] CREATE TABLE [AspNetUsers]...
# info: Microsoft.EntityFrameworkCore.Database.Command
#   Executed DbCommand (Xms) [...] CREATE TABLE [Clientes]...
# info: Microsoft.EntityFrameworkCore.Database.Command
#   Executed DbCommand (Xms) [...] CREATE TABLE [RefreshTokens]...
# info: Microsoft.EntityFrameworkCore.Database.Command
#   Executed DbCommand (Xms) [...] CREATE INDEX [IX_RefreshTokens_Token]...
# ... (todos os índices e FKs)
# INSERT INTO [__EFMigrationsHistory] ...
# Done.
```

---

## ✅ VALIDAÇÃO - Verificar se Banco Criou Correto

### Com SQL Server Management Studio (SSMS)

```sql
-- 1. Verificar se tabelas foram criadas
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_NAME IN ('AspNetUsers', 'AspNetRoles', 'Clientes', 'RefreshTokens')
ORDER BY TABLE_NAME;

-- Resultado esperado (4 tabelas):
-- AspNetRoles
-- AspNetUsers
-- AspNetUserClaims
-- AspNetUserLogins
-- AspNetUserRoles
-- AspNetUserTokens
-- Clientes
-- RefreshTokens

-- 2. Verificar colunas de RefreshTokens
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE, COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'RefreshTokens'
ORDER BY ORDINAL_POSITION;

-- Resultado esperado:
-- Id                | uniqueidentifier | NULL  | NO   | (NEWID())
-- IdentityUserId    | nvarchar         | 450   | NO   | NULL      ← KEY!
-- Token             | nvarchar         | 500   | NO   | NULL
-- CriadoEm          | datetime2        | NULL  | NO   | (GETUTCDATE())
-- ExpiraEm          | datetime2        | NULL  | NO   | NULL
-- Revogado          | bit              | NULL  | NO   | 0
-- RevogadoEm        | datetime2        | NULL  | YES  | NULL
-- IpOrigem          | nvarchar         | 45    | YES  | NULL
-- UserAgent         | nvarchar         | 500   | YES  | NULL

-- 3. Verificar Foreign Key
SELECT CONSTRAINT_NAME, TABLE_NAME, REFERENCED_TABLE_NAME
FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS
WHERE TABLE_NAME = 'RefreshTokens';

-- Resultado esperado:
-- FK_RefreshTokens_AspNetUsers_IdentityUserId | RefreshTokens | AspNetUsers

-- 4. Verificar Índices
SELECT INDEX_NAME, COLUMN_NAME, IS_UNIQUE
FROM INFORMATION_SCHEMA.STATISTICS 
WHERE TABLE_NAME = 'RefreshTokens'
ORDER BY INDEX_NAME;

-- Resultado esperado:
-- IX_RefreshTokens_Token (UNIQUE)
-- IX_RefreshTokens_CriadoEm
-- IX_RefreshTokens_ExpiraEm
-- IX_RefreshTokens_IdentityUserId_Revogado

-- 5. Verificar Role column em Clientes
SELECT COLUMN_NAME, DATA_TYPE, COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Clientes' AND COLUMN_NAME = 'Role';

-- Resultado esperado:
-- Role | int | 0  ← Default value 0 (Cliente)

-- 6. Verificar se migration foi registrada
SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId DESC;

-- Resultado esperado:
-- MigrationId: 20260414054224_AULA02_InitialCreate
-- ProductVersion: 10.0.5
```

---

## 🚨 TROUBLESHOOTING - Erros Comuns

### ❌ Erro 1: "FK Mismatch - same length"

```
Mensagem: Columns participating in foreign key must be defined with same length
Causa: IdentityUserId é nvarchar(128) mas AspNetUsers.Id é nvarchar(450)
Solução: Mudar HasMaxLength(128) → HasMaxLength(450) em RefreshTokenConfiguration
```

### ❌ Erro 2: "The model has pending changes"

```
Mensagem: Add a new migration before updating the database
Causa: Alterações no modelo não foram capturadas em migration
Solução:
  1. dotnet ef migrations remove --force
  2. dotnet ef migrations add AULA02_InitialCreate
```

### ❌ Erro 3: "dotnet-ef not found"

```
Solução:
  dotnet tool install --global dotnet-ef
  dotnet ef --version  # Verificar
```

### ❌ Erro 4: "Connection string not found"

```
Solução: Verificar appsettings.json tem ConnectionStrings:
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=...;Trusted_Connection=true;..."
  }
}
```

### ❌ Erro 5: "Build failed"

```
Solução:
  dotnet clean
  dotnet restore
  dotnet build
```

---

## 📊 Estrutura de Arquivos Esperada

Após PASSO 14, a estrutura deve ser:

```
src/NexusEcommerce.Usuario.Infrastructure/
├── Migrations/
│   ├── 20260414054224_AULA02_InitialCreate.cs          ✅
│   ├── 20260414054224_AULA02_InitialCreate.Designer.cs ✅
│   └── ApplicationDbContextModelSnapshot.cs             ✅
├── Data/
│   ├── ApplicationDbContext.cs
│   ├── Configurations/
│   │   ├── ClienteConfiguration.cs
│   │   └── RefreshTokenConfiguration.cs  (HasMaxLength(450) ← KEY!)
│   └── Migrations/ (VAZIO - nunca usar esta pasta!)
├── Services/
│   ├── TokenService.cs
│   ├── AutenticacaoService.cs
│   └── ClienteService.cs
└── Entities/
    └── RefreshToken.cs
```

**IMPORTANTE:** Nunca usar `/Data/Migrations/` - sempre usar `/Migrations/` (raiz do projeto)

---

## ✅ CHECKLIST FINAL

Antes de passar para PASSO 15, verificar TODOS:

- [ ] Build com `dotnet build` retorna 100% sucesso (0 erros, 0 avisos)
- [ ] EF CLI instalado (`dotnet ef --version` retorna 10.0.5)
- [ ] RefreshTokenConfiguration.cs tem `HasMaxLength(450)` em IdentityUserId
- [ ] ClienteConfiguration.cs tem `Role` com `HasConversion<int>()`
- [ ] Migration file gerado: `20260414HHMMSS_AULA02_InitialCreate.cs`
- [ ] IdentityUserId na migration é `nvarchar(450), maxLength: 450`
- [ ] `dotnet ef database update` retorna "Done" sem erros
- [ ] SQL Server tem tabelas criadas: AspNetUsers, Clientes, RefreshTokens
- [ ] RefreshTokens.IdentityUserId é `nvarchar(450)` (NOT `nvarchar(128)`)
- [ ] Todos os índices criados
- [ ] FK criada com DELETE CASCADE
- [ ] Migration registrada em `__EFMigrationsHistory`

---

## 🎓 Resumo para Ensinar aos Alunos

### O QUE EXPLICAR:

**1. Por quê Migrations?**
- Versionamento de schema do banco de dados
- Rastreamento de mudanças
- Rollback fácil (up/down)
- Reprodução em qualquer máquina

**2. Como funciona:**
- Modificar modelo EF Core
- `dotnet ef migrations add` (captura mudanças em arquivo)
- Verificar arquivo gerado
- `dotnet ef database update` (aplica ao banco real)

**3. Erros comuns (aprender com exemplo):**
- FK mismatch (tipos diferentes = problema)
- Pending changes (configuration não aplicada)
- Pasta errada (usar /Migrations, não /Data/Migrations)

**4. Validação:**
- Usar SQL Server Management Studio
- Verificar tipos de dados
- Confirmar FKs e índices

---

## 📝 Comando Final (Copiar e Colar)

```powershell
# Full script - PASSO 14 Completo
cd "G:\bkp 13-04-2026\Projeto Nexus"

# 1. Preparar
dotnet clean
dotnet restore
dotnet build

# 2. Criar migration
dotnet ef migrations add AULA02_InitialCreate `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# 3. Aplicar ao banco
dotnet ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# 4. Validar build
dotnet build

# ✅ Resultado esperado: "Compilação com êxito" + Database ready!
```

---

## 🎉 PASSO 14 CONCLUÍDO!

Banco de dados criado com sucesso! Pronto para PASSO 15 (Testes de Integração).

**Próximos passos:**
- PASSO 15: Testes de integração (testar endpoints)
- PASSO 16: Testes unitários
- PASSO 17: Documentação final
