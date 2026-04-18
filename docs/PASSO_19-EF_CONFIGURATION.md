# 📖 PASSO 19 - ENTITY FRAMEWORK CONFIGURATION

## 🎯 Objetivo

Mapear as entidades `Cliente` e `Endereco` para o banco de dados usando Fluent API do Entity Framework Core.

---

## 🔑 Conceitos-Chave

### O que é Entity Framework Configuration?

**Entity Framework Core** precisa saber como transformar sua entidade C# em tabela SQL:

```
Entidade (C#)              Banco de Dados (SQL)
┌──────────────────┐      ┌────────────────────┐
│ class Endereco   │      │ TABLE Enderecos    │
│ {                │  ──→ │ {                  │
│   public Guid Id │      │   Id UNIQUEID PK   │
│   public string  │      │   ClienteId GUID FK│
│     Cep          │      │   Cep VARCHAR(10)  │
│   ...            │      │   ...              │
│ }               │      │ }                  │
└──────────────────┘      └────────────────────┘
```

**Como fazer esse mapeamento?**

1. **Data Annotations** (em cima das propriedades) - simples, mas limitado
   ```csharp
   public class Cliente
   {
       [Key]
       public Guid Id { get; }
       
       [Required]
       [StringLength(150)]
       public string NomeCompleto { get; }
   }
   ```

2. **Fluent API** (em arquivo separado) - poderoso e organizado
   ```csharp
   builder.Property(c => c.NomeCompleto)
       .IsRequired()
       .HasColumnType("varchar(150)");
   ```

**Neste projeto**: Usamos **Fluent API** (padrão profissional)

---

## 📁 Arquivos Criados/Modificados

### 1. `EnderecoConfiguration.cs` (NOVO)

**Localização**: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/EnderecoConfiguration.cs`

**Responsabilidade**: Mapear entidade `Endereco` para tabela `Enderecos`

```csharp
public class EnderecoConfiguration : IEntityTypeConfiguration<Endereco>
{
    public void Configure(EntityTypeBuilder<Endereco> builder)
    {
        // Tudo que vai fazer aqui: mapear Endereco → Enderecos
    }
}
```

**Estrutura do arquivo**:

#### A. Nome da Tabela
```csharp
builder.ToTable("Enderecos");
```
→ SQL: `CREATE TABLE Enderecos`

#### B. Chave Primária
```csharp
builder.HasKey(e => e.Id);
```
→ SQL: `Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY`

#### C. Propriedades Simples
```csharp
builder.Property(e => e.ClienteId)
    .IsRequired()
    .HasColumnType("varchar(36)");

builder.Property(e => e.Tipo)
    .IsRequired()
    .HasConversion<int>();  // Enum → int

builder.Property(e => e.Cep)
    .IsRequired()
    .HasColumnType("varchar(10)");

// ... mais propriedades ...

builder.Property(e => e.Ativo)
    .IsRequired()
    .HasDefaultValue(true);
```

#### D. Relacionamentos
```csharp
builder
    .HasOne(e => e.Cliente)              // Um Endereco tem um Cliente
    .WithMany(c => c.Enderecos)          // Um Cliente tem muitos Enderecos
    .HasForeignKey(e => e.ClienteId)     // Chave estrangeira
    .OnDelete(DeleteBehavior.Cascade)    // Se deletar cliente, deleta endereços
    .IsRequired();
```

→ SQL: `FOREIGN KEY (ClienteId) REFERENCES Clientes(Id) ON DELETE CASCADE`

#### E. Índices (Performance)
```csharp
builder.HasIndex(e => new { e.ClienteId, e.Ativo })
    .HasDatabaseName("IX_Enderecos_ClienteId_Ativo");

builder.HasIndex(e => new { e.ClienteId, e.Tipo })
    .HasDatabaseName("IX_Enderecos_ClienteId_Tipo");

builder.HasIndex(e => new { e.ClienteId, e.EhPrincipal })
    .HasDatabaseName("IX_Enderecos_ClienteId_Principal");
```

**Por que índices?**
- ⚡ Queries mais rápidas
- 📊 Especialmente importantes em buscas (WHERE)
- 🎯 Índices compostos: `(ClienteId, Ativo)` = busca por cliente E status

**Exemplos de queries que usam índices**:
```sql
SELECT * FROM Enderecos WHERE ClienteId = '550e8...' AND Ativo = 1;
-- ↑ Usa: IX_Enderecos_ClienteId_Ativo

SELECT * FROM Enderecos WHERE ClienteId = '550e8...' AND Tipo = 3;
-- ↑ Usa: IX_Enderecos_ClienteId_Tipo
```

#### F. Query Filters (Soft Delete Automático)
```csharp
builder.HasQueryFilter(e => e.Ativo);
```

**O que faz?**
Automaticamente filtra por `Ativo = true` em TODAS as queries!

```csharp
// Você escreve:
var enderecos = context.Enderecos.ToList();

// EF Core executa:
SELECT * FROM Enderecos WHERE Ativo = 1;

// Sem você precisar escrever .Where(e => e.Ativo)!
```

**Se você precisa de deletados**:
```csharp
var enderecosComDeletados = context.Enderecos
    .IgnoreQueryFilters()
    .ToList();
```

---

### 2. `ClienteConfiguration.cs` (MODIFICADO)

**Localização**: `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs`

**Mudanças**:

```csharp
// NOVO: Propriedades para soft delete e auditoria
builder.Property(c => c.Ativo)
    .IsRequired()
    .HasDefaultValue(true);

builder.Property(c => c.DataCriacao)
    .IsRequired()
    .HasDefaultValueSql("GETUTCDATE()");

builder.Property(c => c.DataAtualizacao)
    .IsRequired()
    .HasDefaultValueSql("GETUTCDATE()");

// NOVO: Relacionamento com Enderecos
builder
    .HasMany(c => c.Enderecos)
    .WithOne(e => e.Cliente)
    .HasForeignKey(e => e.ClienteId)
    .OnDelete(DeleteBehavior.Cascade);

// NOVO: Query Filter (soft delete)
builder.HasQueryFilter(c => c.Ativo);
```

**SQL Gerado**:
```sql
ALTER TABLE Clientes ADD 
    Ativo BIT NOT NULL DEFAULT 1,
    DataCriacao DATETIME2 DEFAULT GETUTCDATE(),
    DataAtualizacao DATETIME2 DEFAULT GETUTCDATE();
```

---

### 3. `ApplicationDbContext.cs` (MODIFICADO)

**Localização**: `src/NexusEcommerce.Usuario.Infrastructure/Data/ApplicationDbContext.cs`

**Mudança**:
```csharp
// NOVO: DbSet para Enderecos
public DbSet<Endereco> Enderecos { get; set; }
```

**Por que precisa?**
- Sem `DbSet<Endereco>`, EF Core não sabe que existe tabela `Enderecos`
- Com `DbSet<Endereco>`, você pode fazer queries: `context.Enderecos.Where(...)`

---

## 🗄️ SQL Gerado

Após aplicar a configuração, o EF Core gera este SQL (via migration):

```sql
-- Modificar tabela Clientes (PASSO 25)
ALTER TABLE Clientes ADD
    Ativo BIT NOT NULL DEFAULT 1,
    DataCriacao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    DataAtualizacao DATETIME2 NOT NULL DEFAULT GETUTCDATE();

-- Criar tabela Enderecos (PASSO 18)
CREATE TABLE Enderecos (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    ClienteId UNIQUEIDENTIFIER NOT NULL,
    Tipo INT NOT NULL,
    Cep VARCHAR(10) NOT NULL,
    Logradouro VARCHAR(200) NOT NULL,
    Bairro VARCHAR(100) NOT NULL,
    Cidade VARCHAR(100) NOT NULL,
    Estado CHAR(2) NOT NULL,
    Numero VARCHAR(10) NOT NULL,
    Complemento VARCHAR(100),
    EhPrincipal BIT NOT NULL DEFAULT 0,
    Ativo BIT NOT NULL DEFAULT 1,
    DataCriacao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    DataAtualizacao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    -- Foreign Key
    CONSTRAINT FK_Enderecos_Clientes 
        FOREIGN KEY (ClienteId) 
        REFERENCES Clientes(Id) 
        ON DELETE CASCADE
);

-- Criar Índices
CREATE INDEX IX_Enderecos_ClienteId_Ativo 
    ON Enderecos(ClienteId, Ativo);

CREATE INDEX IX_Enderecos_ClienteId_Tipo 
    ON Enderecos(ClienteId, Tipo);

CREATE INDEX IX_Enderecos_ClienteId_Principal 
    ON Enderecos(ClienteId, EhPrincipal);
```

---

## 🔧 Como o EF Core Descobre as Configurações

**Em `ApplicationDbContext.OnModelCreating()`**:

```csharp
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);
    
    // Linha mágica:
    builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
}
```

**O que acontece**:
1. EF Core varre o assembly
2. Procura por classes que implementam `IEntityTypeConfiguration<T>`
3. Automaticamente chama `Configure()` para cada uma
4. Aplica todas as configurações

**Classes descobertas**:
- ✅ `ClienteConfiguration` → Configura `Cliente`
- ✅ `EnderecoConfiguration` → Configura `Endereco`
- ✅ `RefreshTokenConfiguration` → Configura `RefreshToken`

**Benefício**: Você não precisa escrever:
```csharp
// ❌ Não faça isso:
modelBuilder.ApplyConfiguration(new ClienteConfiguration());
modelBuilder.ApplyConfiguration(new EnderecoConfiguration());
// Automático via ApplyConfigurationsFromAssembly!
```

---

## 📊 Exemplo de Dados com Índices

```sql
-- Inserir Cliente
INSERT INTO Clientes (Id, IdentityId, NomeCompleto, Cpf, Email, Role, Ativo)
VALUES ('550e8400-e29b-41d4-a716-446655440000', 'auth0|123', 'João Silva', '12345678900', 'joao@example.com', 0, 1);

-- Inserir Endereço
INSERT INTO Enderecos (Id, ClienteId, Tipo, Cep, Logradouro, Bairro, Cidade, Estado, Numero, Ativo)
VALUES ('550e8400-e29b-41d4-a716-446655440001', '550e8400-e29b-41d4-a716-446655440000', 2, '01310100', 'Avenida Paulista', 'Bela Vista', 'São Paulo', 'SP', '100', 1);

-- Query que usa IX_Enderecos_ClienteId_Ativo
SELECT * FROM Enderecos 
WHERE ClienteId = '550e8400-e29b-41d4-a716-446655440000' AND Ativo = 1;
```

---

## ⚙️ Conceitos Avançados

### 1. `HasConversion<int>()` para Enums

```csharp
builder.Property(e => e.Tipo)
    .IsRequired()
    .HasConversion<int>();
```

**O que faz?**
```csharp
// C#
public enum TipoEndereco { Residencial = 0, Comercial = 1, ... }

// SQL (armazenado como inteiro)
INSERT INTO Enderecos (Tipo) VALUES (0);  -- Residencial
INSERT INTO Enderecos (Tipo) VALUES (1);  -- Comercial
```

**Vantagem**: Performance (comparação int é mais rápida que string)

### 2. `OnDelete(DeleteBehavior.Cascade)`

```csharp
builder
    .HasOne(e => e.Cliente)
    .WithMany(c => c.Enderecos)
    .HasForeignKey(e => e.ClienteId)
    .OnDelete(DeleteBehavior.Cascade);
```

**O que faz?**
```sql
DELETE FROM Clientes WHERE Id = '550e8...';
-- SQL Server automaticamente executa:
DELETE FROM Enderecos WHERE ClienteId = '550e8...';
```

### 3. `HasDefaultValueSql()`

```csharp
builder.Property(e => e.DataCriacao)
    .IsRequired()
    .HasDefaultValueSql("GETUTCDATE()");
```

**O que faz?**
```sql
INSERT INTO Enderecos (Id, ClienteId, ...) 
VALUES ('550e8...', '550e8...', ...);
-- DataCriacao é preenchido automaticamente com GETUTCDATE()
-- Valor atual do servidor SQL Server
```

---

## 🧪 Verificar Configuração Localmente

### 1. Compilar
```bash
dotnet build
# Deve passar sem erros
```

### 2. Ver schema gerado
```bash
# Listar migrations
dotnet ef migrations list

# Será criado um arquivo: Migrations/20240413xxxxxx_Passo18_Endereco.cs
```

---

## 🎓 Para o Aluno

**Padrão a seguir**:
1. Criar entidade no Domain
2. Criar Configuration na Infrastructure
3. Adicionar DbSet no DbContext
4. Fazer migration

**Regra de ouro**:
- Uma entidade = Uma configuração
- Configurações vão em `Data/Configurations`
- Implementam `IEntityTypeConfiguration<T>`

---

## 📚 Resumo

| Conceito | Código | SQL Gerado |
|----------|--------|-----------|
| **Tabela** | `builder.ToTable("Enderecos")` | `CREATE TABLE Enderecos` |
| **PK** | `builder.HasKey(e => e.Id)` | `PRIMARY KEY (Id)` |
| **Propriedade** | `builder.Property(e => e.Cep).HasColumnType("varchar(10)")` | `Cep VARCHAR(10)` |
| **Relacionamento** | `builder.HasOne(...).WithMany(...)` | `FOREIGN KEY` |
| **Índice** | `builder.HasIndex(...)` | `CREATE INDEX` |
| **Query Filter** | `builder.HasQueryFilter(e => e.Ativo)` | `WHERE Ativo = 1` |

---

**Próximo**: PASSO 20 - DTOs de Endereco
