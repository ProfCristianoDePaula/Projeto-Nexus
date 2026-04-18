# 🔧 PASSO 14 - TROUBLESHOOTING COMPLETO: Migrations sem Erros

## 📋 Resumo dos Problemas Encontrados

Ao tentar criar e aplicar migrations, encontramos os seguintes problemas:

### ❌ Erro 1: Múltiplas Pastas de Migrations
```
❌ Problema: 2 pastas com migrations diferentes
├── src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/
└── src/NexusEcommerce.Usuario.Infrastructure/Migrations/

Causa: EF Core criou migrations em local errado
Solução: Manter APENAS uma pasta
```

### ❌ Erro 2: "The model for context 'ApplicationDbContext' has pending changes"
```
Mensagem: Add a new migration before updating the database
Causa: Mudanças no modelo EF Core não capturadas em migration
Solução: Remover migrations antigas e criar nova migration que capture TUDO
```

### ❌ Erro 3: "Columns participating in a foreign key relationship must be defined with the same length"
```
Erro SQL: FK mismatch - IdentityUserId vs AspNetUsers.Id
Causa: Tipo de dado diferente na FK
Solução: Garantir que IdentityUserId tem HasMaxLength(128) - MESMO que AspNetUsers.Id
```

---

## ✅ SOLUÇÃO PASSO A PASSO (PARA REPLICAR COM ALUNOS)

### 📍 ETAPA 1: Limpeza de Migrations Antigas

```bash
# 1. REMOVER arquivos antigos da pasta ERRADA
# Navegar para: src/NexusEcommerce.Usuario.Infrastructure/Data/Migrations/
# Deletar manualmente ou via PowerShell:

Remove-Item "src\NexusEcommerce.Usuario.Infrastructure\Data\Migrations\*" -Recurse -Force

# 2. Verificar se a pasta vazia ficou
# Resultado esperado: Pasta vazia (sem arquivos .cs)
```

### 📍 ETAPA 2: Verificar DbContext e Configurações

```bash
# ✅ Verificar se ApplicationDbContext.cs tem:

public DbSet<Cliente> Clientes { get; set; }
public DbSet<RefreshToken> RefreshTokens { get; set; }

# ✅ Verificar se OnModelCreating aplica configurações:

protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);
    
    // Aplicar todas as configurações automáticas
    builder.ApplyConfigurationsFromAssembly(
        typeof(ApplicationDbContext).Assembly);
}
```

### 📍 ETAPA 3: Verificar Program.cs - DbContext Registration

```bash
# ✅ Verificar se Program.cs tem:

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

# ✅ Verificar ConnectionString em appsettings.json:

{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=...;Trusted_Connection=true;..."
  }
}
```

### 📍 ETAPA 4: Build Limpo

```bash
# 1. Limpar build anterior
dotnet clean

# 2. Restaurar dependências
dotnet restore

# 3. Build sem erros
dotnet build

# Resultado esperado: ✅ Build succeeded
```

### 📍 ETAPA 5: Verificar EF Core CLI

```bash
# 1. Verificar se dotnet-ef está instalado
dotnet ef --version

# Resultado esperado: Entity Framework Core .NET Command-line Tools 10.0.5

# 2. Se não estiver instalado:
dotnet tool install --global dotnet-ef

# 3. Atualizar se necessário:
dotnet tool update --global dotnet-ef
```

### 📍 ETAPA 6: Criar Migration (CORRETO)

```bash
# Navegar para raiz do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Comando CORRETO:
dotnet ef migrations add AULA02_InitialCreate `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# Resultado esperado:
# Build started...
# Build succeeded.
# Done. To undo this action, use 'ef migrations remove'

# ✅ Arquivo criado:
# src/NexusEcommerce.Usuario.Infrastructure/Migrations/
#   └── TIMESTAMP_AULA02_InitialCreate.cs
#   └── TIMESTAMP_AULA02_InitialCreate.Designer.cs
```

### 📍 ETAPA 7: VERIFICAR Migration Gerada

```bash
# Abrir arquivo gerado:
# src/NexusEcommerce.Usuario.Infrastructure/Migrations/TIMESTAMP_AULA02_InitialCreate.cs

# ✅ Procurar por seção RefreshTokens:
# Deve conter:
# - IdentityUserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, ...)
#   ↑ IMPORTANTE: maxLength: 128 (não pode ser diferente)

# - ForeignKey para AspNetUsers.Id
# - Índices (Token UNIQUE, IdentityUserId+Revogado, etc)
# - CriadoEm com GETUTCDATE()
# - Coluna Role em Clientes com defaultValue: 0

# Se houver algum problema, remover e recriar:
dotnet ef migrations remove --force
```

### 📍 ETAPA 8: Aplicar Migration (O MOMENTO DA VERDADE)

```bash
# Comando para aplicar migration:
dotnet ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# Resultado esperado:
# Build started...
# Build succeeded.
# Applying migration 'TIMESTAMP_AULA02_InitialCreate'
# Done.

# ✅ Banco atualizado com sucesso!
```

### 📍 ETAPA 9: Validar Banco de Dados

```bash
# 1. Conectar ao SQL Server com SQL Server Management Studio
# 2. Verificar se tabelas foram criadas:

-- Tabelas esperadas:
SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME IN ('AspNetUsers', 'Clientes', 'RefreshTokens')

-- Verificar colunas RefreshTokens:
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'RefreshTokens'

-- ✅ Resultado esperado:
-- Id                | uniqueidentifier | NULL  | NO
-- IdentityUserId    | nvarchar         | 128   | NO
-- Token             | nvarchar         | 500   | NO
-- CriadoEm          | datetime2        | NULL  | NO
-- ExpiraEm          | datetime2        | NULL  | NO
-- Revogado          | bit              | NULL  | NO (default 0)
-- RevogadoEm        | datetime2        | NULL  | YES
-- IpOrigem          | nvarchar         | 45    | YES
-- UserAgent         | nvarchar         | 500   | YES

-- Verificar Índices:
SELECT INDEX_NAME, COLUMN_NAME
FROM INFORMATION_SCHEMA.STATISTICS 
WHERE TABLE_NAME = 'RefreshTokens'

-- ✅ Deve ter:
-- IX_RefreshTokens_Token (UNIQUE)
-- IX_RefreshTokens_CriadoEm
-- IX_RefreshTokens_ExpiraEm
-- IX_RefreshTokens_IdentityUserId_Revogado

-- Verificar Foreign Keys:
SELECT CONSTRAINT_NAME, TABLE_NAME, REFERENCED_TABLE_NAME
FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS
WHERE TABLE_NAME = 'RefreshTokens'

-- ✅ Deve ter FK para AspNetUsers com DELETE CASCADE
```

---

## 🚨 POSSÍVEIS ERROS E SOLUÇÕES

### ❌ Erro: "dotnet-ef not found"
```powershell
# Solução:
dotnet tool install --global dotnet-ef
dotnet ef --version  # Verificar instalação
```

### ❌ Erro: "The model for context has pending changes"
```powershell
# Solução:
# 1. Remover migration anterior
dotnet ef migrations remove --force

# 2. Verificar se todas as configurações estão em ApplicationDbContext.OnModelCreating
# 3. Recriar migration
dotnet ef migrations add AULA02_InitialCreate --force
```

### ❌ Erro: "Connection string not found"
```powershell
# Solução: Verificar appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NexusEcommerce;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

### ❌ Erro: "FK mismatch - same length and scale"
```powershell
# Solução: Verificar RefreshTokenConfiguration.cs

builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(128);  # ← IMPORTANTE: Deve ser 128 (AspNetUsers.Id é nvarchar(450))
```

### ❌ Erro: "Build failed with warnings"
```powershell
# Solução:
dotnet clean
dotnet restore
dotnet build --no-restore
```

### ❌ Erro: "Columns participating in FK must have same length"
```powershell
# Causa: IdentityUserId não tem maxLength
# Solução:

# ❌ ERRADO:
builder.Property(rt => rt.IdentityUserId).IsRequired();

# ✅ CORRETO:
builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(128);  # ← OBRIGATÓRIO!
```

---

## 📊 Estrutura Esperada de Arquivos

```
src/NexusEcommerce.Usuario.Infrastructure/
├── Migrations/
│   ├── 20260414HHMMSS_AULA02_InitialCreate.cs         ✅ AQUI
│   ├── 20260414HHMMSS_AULA02_InitialCreate.Designer.cs  ✅ AQUI
│   └── ApplicationDbContextModelSnapshot.cs            ✅ AQUI
├── Data/
│   ├── ApplicationDbContext.cs
│   ├── Migrations/  (VAZIO ou NÃO EXISTE) ← ❌ DELETAR!
│   └── Configurations/
│       ├── ClienteConfiguration.cs
│       └── RefreshTokenConfiguration.cs
└── Services/
    ├── TokenService.cs
    └── AutenticacaoService.cs
```

---

## ✅ CHECKLIST FINAL

Antes de executar migrations, verificar TODOS os itens:

- [ ] ApplicationDbContext.cs tem `public DbSet<RefreshToken> RefreshTokens`
- [ ] ApplicationDbContext.cs tem `public DbSet<Cliente> Clientes`
- [ ] OnModelCreating chama `builder.ApplyConfigurationsFromAssembly(...)`
- [ ] RefreshTokenConfiguration.cs tem `HasMaxLength(128)` em IdentityUserId
- [ ] ClienteConfiguration.cs tem `Role` com `HasConversion<int>()`
- [ ] Program.cs registra `AddScoped<ITokenService, TokenService>()`
- [ ] Program.cs registra `AddScoped<IAutenticacaoService, AutenticacaoService>()`
- [ ] appsettings.json tem ConnectionString válida
- [ ] JwtSettings configurado em appsettings.json
- [ ] `dotnet ef --version` retorna versão correta
- [ ] `dotnet build` sem erros
- [ ] Pasta `/Data/Migrations/` vazia ou deletada
- [ ] Pasta `/Migrations/` é a única usada

---

## 🎓 Resumo para Replicar com Alunos

### O QUE EXPLICAR:

1. **Migrations no EF Core**
   - O que são (versionamento do schema)
   - Por que existem (rastrear mudanças)
   - Como funcionam (Up/Down)

2. **Fluxo Correto**
   ```
   1. Modificar modelos (RefreshToken, Role em Cliente)
   ↓
   2. `dotnet ef migrations add` (cria arquivo com mudanças)
   ↓
   3. Verificar arquivo (procurar por erros)
   ↓
   4. `dotnet ef database update` (aplica ao banco)
   ↓
   5. Validar com SQL Server Management Studio
   ```

3. **Erros Comuns**
   - FK mismatch: maxLength deve ser igual
   - Pasta errada: sempre usar `/Migrations`
   - Pending changes: remover migration com `--force`

4. **Troubleshooting**
   - Limpar build: `dotnet clean`
   - Restaurar: `dotnet restore`
   - Reconstruir: `dotnet build`

---

## 📝 Comando Final (Copiar e Colar)

```powershell
# Navegar para raiz do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# 1. Limpar build
dotnet clean

# 2. Restaurar
dotnet restore

# 3. Build
dotnet build

# 4. Criar migration
dotnet ef migrations add AULA02_InitialCreate `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# 5. Aplicar
dotnet ef database update `
  --project "src/NexusEcommerce.Usuario.Infrastructure" `
  --startup-project "src/NexusEcommerce.Usuario.API"

# 6. Validar
dotnet build  # Deve compilar sem erros
```

