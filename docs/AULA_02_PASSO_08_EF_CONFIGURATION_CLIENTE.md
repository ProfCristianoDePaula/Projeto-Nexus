# 🎯 PASSO 08: Configuração Entity Framework - Cliente

## 🎯 Objetivo

Configurar o mapeamento da entidade `Cliente` usando **Entity Framework Core Fluent API**, especificando chaves primárias, indices, propriedades obrigatórias, e a **navegação do relacionamento 1:N**. Esta configuração garante que o banco de dados seja criado corretamente e que as queries sejam otimizadas.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Infrastructure/
    └── Data/
        └── Configurations/
            └── ClienteConfiguration.cs    ← CRIAR (nova classe)
```

---

## 📚 Conceito

### O que é EF Configuration?

A **Fluent API** do Entity Framework Core permite configurar como as entidades são mapeadas para o banco de dados:

```csharp
modelBuilder.Entity<Cliente>()
    .HasKey(c => c.ClienteId)           // Chave primária
    .ToTable("Clientes")                // Nome da tabela
    .HasMany(c => c.Enderecos)          // Relacionamento
    .WithOne(e => e.Cliente)            // Lado inverso
    .HasForeignKey(e => e.ClienteId);   // FK
```

### Estrutura de Configuração

```text
┌────────────────────────────────────┐
│    ClienteConfiguration.cs         │
├────────────────────────────────────┤
│ Implements                         │
│ IEntityTypeConfiguration<Cliente>  │
│                                    │
│ Method: Configure()                │
│  ├─ HasKey                         │
│  ├─ ToTable                        │
│  ├─ HasMany/WithOne (1:N)         │
│  ├─ Property() for each field      │
│  ├─ HasIndex for performance       │
│  └─ HasQueryFilter (soft delete)   │
└────────────────────────────────────┘
```

### Componentes Configuráveis

| Componente | Tipo | Descrição |
|-----------|------|-----------|
| **HasKey** | Obrigatório | Define a chave primária (ClienteId) |
| **Property** | Obrigatório | Configura cada propriedade do cliente |
| **HasMany/WithOne** | Recomendado | Define relacionamento 1:N |
| **HasForeignKey** | Recomendado | Especifica qual é a FK no lado N |
| **HasIndex** | Recomendado | Otimiza queries frequentes (Email, CPF) |
| **IsRequired** | Recomendado | Marca campos obrigatórios |
| **HasMaxLength** | Recomendado | Limita tamanho de strings |

---

## 🔍 Detalhes

### Configuração Padrão para Cliente

```csharp
public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        // 1. Chave Primária
        builder.HasKey(c => c.ClienteId);

        // 2. Nome da Tabela
        builder.ToTable("Clientes");

        // 3. Propriedades Value Objects
        builder.OwnsOne(c => c.Email, email =>
        {
            email.Property(e => e.Valor)
                .HasColumnName("Email")
                .IsRequired()
                .HasMaxLength(255);
        });

        builder.OwnsOne(c => c.Cpf, cpf =>
        {
            cpf.Property(c => c.Numero)
                .HasColumnName("Cpf")
                .IsRequired()
                .HasMaxLength(11);
        });

        // 4. Propriedades Escalares
        builder.Property(c => c.Role)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(c => c.DataCriacao)
            .IsRequired();

        builder.Property(c => c.DataUltimaAtualizacao)
            .IsRequired();

        builder.Property(c => c.Ativo)
            .IsRequired()
            .HasDefaultValue(true);

        // 5. Índices para Performance
        builder.HasIndex(c => c.Email, "IX_Clientes_Email")
            .IsUnique();

        builder.HasIndex(c => c.Cpf, "IX_Clientes_CPF")
            .IsUnique();

        builder.HasIndex(c => c.Ativo, "IX_Clientes_Ativo");

        // 6. Relacionamento 1:N com Endereco
        builder.HasMany(c => c.Enderecos)
            .WithOne(e => e.Cliente)
            .HasForeignKey(e => e.ClienteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
```

### Detalhamento de Cada Parte

```csharp
// 1️⃣ CHAVE PRIMÁRIA (obrigatório)
builder.HasKey(c => c.ClienteId);
// Resultado SQL: PRIMARY KEY (ClienteId)

// 2️⃣ NOME DA TABELA
builder.ToTable("Clientes");
// Resultado SQL: CREATE TABLE Clientes

// 3️⃣ VALUE OBJECTS - Email
builder.OwnsOne(c => c.Email, email =>
{
    // Owned types são incorporadas na mesma tabela
    email.Property(e => e.Valor)
        .HasColumnName("Email")      // Coluna SQL
        .IsRequired()                // NOT NULL
        .HasMaxLength(255);          // VARCHAR(255)
    // Resultado: Uma coluna "Email" na tabela Clientes
});

// 4️⃣ VALUE OBJECTS - CPF
builder.OwnsOne(c => c.Cpf, cpf =>
{
    cpf.Property(c => c.Numero)
        .HasColumnName("Cpf")
        .IsRequired()
        .HasMaxLength(11);
    // Resultado: Uma coluna "Cpf" na tabela Clientes
});

// 5️⃣ ENUMERAÇÕES - Role
builder.Property(c => c.Role)
    .HasConversion<int>()   // Armazena como INT (0, 1, 2)
    .IsRequired();          // NOT NULL

// 6️⃣ DATA/HORA
builder.Property(c => c.DataCriacao)
    .IsRequired();          // NOT NULL

// 7️⃣ BOOLEANO COM DEFAULT
builder.Property(c => c.Ativo)
    .IsRequired()
    .HasDefaultValue(true);  // DEFAULT 1

// 8️⃣ ÍNDICES - Email (único)
builder.HasIndex(c => c.Email, "IX_Clientes_Email")
    .IsUnique();            // UNIQUE INDEX
// Resultado: CREATE UNIQUE INDEX IX_Clientes_Email ON Clientes(Email)

// 9️⃣ ÍNDICES - CPF (único)
builder.HasIndex(c => c.Cpf, "IX_Clientes_CPF")
    .IsUnique();
// Resultado: CREATE UNIQUE INDEX IX_Clientes_CPF ON Clientes(Cpf)

// 🔟 ÍNDICES - Ativo (para filtros)
builder.HasIndex(c => c.Ativo, "IX_Clientes_Ativo");
// Resultado: CREATE INDEX IX_Clientes_Ativo ON Clientes(Ativo)

// 1️⃣1️⃣ RELACIONAMENTO 1:N
builder.HasMany(c => c.Enderecos)      // Cliente tem muitos Enderecos
    .WithOne(e => e.Cliente)           // Endereco tem um Cliente
    .HasForeignKey(e => e.ClienteId)   // FK está em Endereco
    .OnDelete(DeleteBehavior.Cascade);  // Cascata de deleção
// Resultado: Chave estrangeira ClienteId na tabela Enderecos com cascata
```

---

## 💡 Por que?

1. **Controle Explícito**: Define exatamente como mapear Client para banco de dados
2. **Performance**: Índices em Email e CPF aceleram buscas
3. **Integridade**: Validações de tamanho e obrigatoriedade no banco
4. **Relacionamentos**: Cascata garante consistência de dados
5. **Flexibilidade**: Pode ser alterado sem mudança no código da entidade
6. **Manutenibilidade**: Separação entre lógica de domínio e mapeamento

---

## ✅ Resultado Esperado

### Tabela SQL Resultante

```sql
CREATE TABLE Clientes (
    ClienteId UNIQUEIDENTIFIER PRIMARY KEY,
    Email NVARCHAR(255) NOT NULL,
    Cpf NVARCHAR(11) NOT NULL,
    Role INT NOT NULL,
    DataCriacao DATETIME2 NOT NULL,
    DataUltimaAtualizacao DATETIME2 NOT NULL,
    Ativo BIT NOT NULL DEFAULT 1
);

CREATE UNIQUE INDEX IX_Clientes_Email ON Clientes(Email);
CREATE UNIQUE INDEX IX_Clientes_CPF ON Clientes(Cpf);
CREATE INDEX IX_Clientes_Ativo ON Clientes(Ativo);
```

### Verificação de Configuração

```csharp
// Em DbContext (veja PASSO 11):
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Esta configuração será aplicada:
    modelBuilder.ApplyConfiguration(new ClienteConfiguration());
}

// Resultado: Mapeamento automático e correto
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `ClienteConfiguration.cs` criado em `Infrastructure/Data/Configurations/`
- ✅ Implementa `IEntityTypeConfiguration<Cliente>`
- ✅ Método `Configure()` define HasKey e ToTable
- ✅ Value Objects (Email, Cpf) são configurados com OwnsOne
- ✅ Propriedades escalares têm HasConversion ou HasDefaultValue conforme necessário
- ✅ Índices estão definidos para Email, CPF e Ativo
- ✅ Relacionamento 1:N com HasMany/WithOne está configurado
- ✅ DeleteBehavior.Cascade está definido para manter integridade
- ✅ Classe compila sem erros

---

## 📄 Arquivo Completo

### ClienteConfiguration.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusEcommerce.Domain.Entities;

namespace NexusEcommerce.Infrastructure.Data.Configurations
{
    /// <summary>
    /// Configuração do mapeamento Entity Framework Core para a entidade Cliente
    /// Define chaves, índices, relacionamentos e comportamentos no banco de dados
    /// </summary>
    public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
    {
        /// <summary>
        /// Configura como a entidade Cliente é mapeada para o banco de dados
        /// </summary>
        public void Configure(EntityTypeBuilder<Cliente> builder)
        {
            // ============================================================================
            // 1. CHAVE PRIMÁRIA
            // ============================================================================
            builder.HasKey(c => c.ClienteId);

            // ============================================================================
            // 2. NOME DA TABELA
            // ============================================================================
            builder.ToTable("Clientes");

            // ============================================================================
            // 3. VALUE OBJECTS - Email (Owned Type)
            // ============================================================================
            builder.OwnsOne(c => c.Email, email =>
            {
                email.Property(e => e.Valor)
                    .HasColumnName("Email")
                    .IsRequired()
                    .HasMaxLength(255)
                    .HasComment("Email do cliente - Validado RFC 5322");

                // Email também tem Normalizado e Mascarado, mas não persistimos
                // Eles são propriedades computadas/read-only
            });

            // ============================================================================
            // 4. VALUE OBJECTS - CPF (Owned Type)
            // ============================================================================
            builder.OwnsOne(c => c.Cpf, cpf =>
            {
                cpf.Property(c => c.Numero)
                    .HasColumnName("Cpf")
                    .IsRequired()
                    .HasMaxLength(11)
                    .HasComment("CPF do cliente - Apenas números, validado módulo 11");

                // CPF também tem Formatado, mas é propriedade read-only
            });

            // ============================================================================
            // 5. PROPRIEDADES ESCALARES - Role (Enum)
            // ============================================================================
            builder.Property(c => c.Role)
                .HasConversion<int>()  // Armazena como INT (0=Cliente, 1=Gerente, 2=Admin)
                .IsRequired()
                .HasComment("Papel do usuário no sistema (0=Cliente, 1=Gerente, 2=Admin)");

            // ============================================================================
            // 6. PROPRIEDADES ESCALARES - Datas
            // ============================================================================
            builder.Property(c => c.DataCriacao)
                .IsRequired()
                .HasComment("Data de criação do registro em UTC");

            builder.Property(c => c.DataUltimaAtualizacao)
                .IsRequired()
                .HasComment("Data da última atualização em UTC");

            // ============================================================================
            // 7. PROPRIEDADES ESCALARES - Soft Delete
            // ============================================================================
            builder.Property(c => c.Ativo)
                .IsRequired()
                .HasDefaultValue(true)
                .HasComment("Indica se o cliente está ativo (true) ou deletado logicamente (false)");

            // ============================================================================
            // 8. ÍNDICES PARA PERFORMANCE
            // ============================================================================

            // Índice único para Email (nunca dois clientes com mesmo email)
            builder.HasIndex(c => c.Email, "IX_Clientes_Email")
                .IsUnique()
                .HasComment("Email deve ser único para autenticação");

            // Índice único para CPF (nunca dois clientes com mesmo CPF)
            builder.HasIndex(c => c.Cpf, "IX_Clientes_CPF")
                .IsUnique()
                .HasComment("CPF deve ser único para validação de identidade");

            // Índice para Ativo (usado em query filters e listagens)
            builder.HasIndex(c => c.Ativo, "IX_Clientes_Ativo")
                .HasComment("Índice para filtrar clientes ativos rapidamente");

            // ============================================================================
            // 9. RELACIONAMENTO 1:N COM ENDERECO
            // ============================================================================
            builder.HasMany(c => c.Enderecos)
                .WithOne(e => e.Cliente)
                .HasForeignKey(e => e.ClienteId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasComment("Um cliente pode ter múltiplos endereços. Deleção em cascata mantém integridade.");

            // ============================================================================
            // 10. CONFIGURAÇÕES ADICIONAIS
            // ============================================================================

            // ClienteId é imutável após criação (init-only)
            // Isso é declarado no modelo, não precisa de configuração aqui

            // Navegar para endereços é lazy-loaded quando necessário
            // Propriedade é virtual no Endereco para suportar lazy loading
        }
    }
}
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 09: EF Configuration Endereco

No próximo passo, configuraremos a entidade `Endereco` especificando suas propriedades, índices, e o lado Endereco do relacionamento 1:N.

**Arquivo a Criar**: `AULA_02_PASSO_09_EF_CONFIGURATION_ENDERECO.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 08 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Implementar a configuração e registrá-la no DbContext (PASSO 11).
