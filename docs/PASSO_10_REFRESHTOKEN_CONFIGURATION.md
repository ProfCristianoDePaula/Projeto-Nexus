# PASSO 10: Criar RefreshTokenConfiguration (EF Core)

## 📋 Objetivo

Criar a configuração EF Core para a entidade `RefreshToken`, mapeando:
- Propriedades e seus tipos no banco de dados
- Chave primária e foreign keys
- Índices para performance
- Relacionamentos (1:N com IdentityUser)
- Constraints e validações no banco

## 🎯 O que será realizado?

Criar `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/RefreshTokenConfiguration.cs` com:

### Implementação de IEntityTypeConfiguration<RefreshToken>

```csharp
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        // Mapear propriedades
        // Definir PK, FK, Índices
        // Configurar relacionamentos
    }
}
```

## 📊 Configurações Necessárias

### 1. **Chave Primária**
```csharp
// Id: Guid (PK)
builder.HasKey(rt => rt.Id);

// Gerado automaticamente pelo banco (newid() no SQL Server)
builder.Property(rt => rt.Id)
    .HasDefaultValueSql("NEWID()");
```

### 2. **Foreign Key**
```csharp
// IdentityUserId: string (FK → AspNetUsers)
builder.Property(rt => rt.IdentityUserId)
    .IsRequired()
    .HasMaxLength(128);

// Relacionamento com IdentityUser
builder.HasOne<IdentityUser>()
    .WithMany()
    .HasForeignKey(rt => rt.IdentityUserId)
    .OnDelete(DeleteBehavior.Cascade);
```

### 3. **Token (Propriedade Importante)**
```csharp
// Token: string (armazenado em plaintext, pode ser hasheado futuramente)
builder.Property(rt => rt.Token)
    .IsRequired()
    .HasMaxLength(500);

// Índice unique para rápida busca
builder.HasIndex(rt => rt.Token)
    .IsUnique()
    .HasDatabaseName("IX_RefreshTokens_Token");
```

### 4. **Datas de Controle**
```csharp
// CriadoEm: DateTime (UTC)
builder.Property(rt => rt.CriadoEm)
    .IsRequired()
    .HasDefaultValueSql("GETUTCDATE()");

// ExpiraEm: DateTime (UTC)
builder.Property(rt => rt.ExpiraEm)
    .IsRequired();

// RevogadoEm: DateTime? (nullable)
builder.Property(rt => rt.RevogadoEm);
```

### 5. **Flags de Controle**
```csharp
// Revogado: bool (padrão: false)
builder.Property(rt => rt.Revogado)
    .IsRequired()
    .HasDefaultValue(false);
```

### 6. **Auditoria (IP e User-Agent)**
```csharp
// IpOrigem: string? (nullable, para auditoria)
builder.Property(rt => rt.IpOrigem)
    .HasMaxLength(45);  // Máximo de IPv6

// UserAgent: string? (nullable, para auditoria)
builder.Property(rt => rt.UserAgent)
    .HasMaxLength(500);
```

### 7. **Nome da Tabela**
```csharp
// Nome da tabela no banco
builder.ToTable("RefreshTokens");
```

## 🗄️ Schema SQL Resultante

```sql
CREATE TABLE [RefreshTokens] (
    [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT (NEWID()),
    [IdentityUserId] NVARCHAR(128) NOT NULL,
    [Token] NVARCHAR(500) NOT NULL,
    [CriadoEm] DATETIME2 NOT NULL DEFAULT (GETUTCDATE()),
    [ExpiraEm] DATETIME2 NOT NULL,
    [Revogado] BIT NOT NULL DEFAULT 0,
    [RevogadoEm] DATETIME2 NULL,
    [IpOrigem] NVARCHAR(45) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    
    CONSTRAINT [FK_RefreshTokens_AspNetUsers_IdentityUserId] 
        FOREIGN KEY ([IdentityUserId]) 
        REFERENCES [AspNetUsers]([Id]) 
        ON DELETE CASCADE
);

CREATE UNIQUE INDEX [IX_RefreshTokens_Token] ON [RefreshTokens]([Token]);
CREATE INDEX [IX_RefreshTokens_IdentityUserId] ON [RefreshTokens]([IdentityUserId]);
CREATE INDEX [IX_RefreshTokens_ExpiraEm] ON [RefreshTokens]([ExpiraEm]);
```

## 🔍 Índices Necessários

| Índice | Tipo | Motivo | Queries Afetadas |
|--------|------|--------|------------------|
| `IX_RefreshTokens_Token` | UNIQUE | Buscar por token (validação, revogação) | ValidarRefreshTokenAsync, RevogarRefreshTokenAsync |
| `IX_RefreshTokens_IdentityUserId` | Normal | Buscar tokens de um usuário (logout múltiplas sessões) | Limpeza de tokens revogados |
| `IX_RefreshTokens_ExpiraEm` | Normal | Limpeza de tokens expirados | Batch de manutenção |

## 📝 Relacionamentos

### RefreshToken → IdentityUser (N:1)
```
RefreshToken (muitos)  ──────→  IdentityUser (um)
   FK: IdentityUserId   ←────  PK: Id

Exemplo:
- Usuário A pode ter múltiplos RefreshTokens (web, mobile, desktop)
- Cada RefreshToken aponta para um único IdentityUser
- OnDelete: CASCADE (se usuário é deletado, tokens são deletados)
```

## ✅ Checklist de Implementação

- [ ] Criar arquivo RefreshTokenConfiguration.cs
- [ ] Implementar IEntityTypeConfiguration<RefreshToken>
- [ ] Configurar HasKey(Id)
- [ ] Configurar Property(IdentityUserId)
  - [ ] IsRequired()
  - [ ] HasMaxLength(128)
- [ ] Configurar Property(Token)
  - [ ] IsRequired()
  - [ ] HasMaxLength(500)
  - [ ] HasIndex UNIQUE
- [ ] Configurar Property(CriadoEm)
  - [ ] IsRequired()
  - [ ] HasDefaultValueSql("GETUTCDATE()")
- [ ] Configurar Property(ExpiraEm)
  - [ ] IsRequired()
- [ ] Configurar Property(Revogado)
  - [ ] IsRequired()
  - [ ] HasDefaultValue(false)
- [ ] Configurar Property(RevogadoEm)
- [ ] Configurar Property(IpOrigem)
  - [ ] HasMaxLength(45)
- [ ] Configurar Property(UserAgent)
  - [ ] HasMaxLength(500)
- [ ] Configurar HasOne<IdentityUser>()
  - [ ] WithMany()
  - [ ] HasForeignKey(IdentityUserId)
  - [ ] OnDelete(DeleteBehavior.Cascade)
- [ ] Configurar ToTable("RefreshTokens")
- [ ] Adicionar comentários linha a linha em português
- [ ] Executar run_build()
- [ ] Verificar que ApplicationDbContext aplica configuração
- [ ] Prosseguir para PASSO 11

## 🔄 Sequência de Implementação

```
PASSO 09 ✅ (AutenticacaoService Implementation)
    ↓
PASSO 10 🔄 (RefreshTokenConfiguration) ← AGORA
    ↓
PASSO 11 (ClienteConfiguration)
    ↓
PASSO 12+ (AuthController, etc)
```

## 📚 Padrão EF Core

```csharp
// Padrão para configurações:
public class MinhaConfiguration : IEntityTypeConfiguration<MinhaEntidade>
{
    public void Configure(EntityTypeBuilder<MinhaEntidade> builder)
    {
        // HasKey: chave primária
        builder.HasKey(x => x.Id);
        
        // Property: configurar propriedade específica
        builder.Property(x => x.Nome)
            .IsRequired()
            .HasMaxLength(255);
        
        // HasOne/HasMany: relacionamentos
        builder.HasOne<OutraEntidade>()
            .WithMany()
            .HasForeignKey(x => x.OutraEntidadeId);
        
        // ToTable: nome da tabela
        builder.ToTable("MinhaTabela");
    }
}
```

## 🎓 Sobre IEntityTypeConfiguration

```csharp
// Vantagens de usar IEntityTypeConfiguration:
// 1. Separação de Responsabilidades: cada entidade tem sua configuração
// 2. Organização: não polui o OnModelCreating do DbContext
// 3. Reutilização: configurações podem ser compartilhadas
// 4. Testabilidade: fácil testar configurações isoladamente
// 5. Descoberta Automática: ApplyConfigurationsFromAssembly encontra automaticamente

// ApplicationDbContext:
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);
    
    // Aplicar todas as configurações encontradas no assembly
    builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    
    // Resultado:
    // - ClienteConfiguration é aplicada
    // - RefreshTokenConfiguration é aplicada (após PASSO 10)
    // - Qualquer nova configuração futura é aplicada automaticamente
}
```

---

**Status**: Pronto para implementação  
**Bloqueadores**: Nenhum  
**Próximo Passo**: Criar arquivo RefreshTokenConfiguration.cs e configurar propriedades/relacionamentos
