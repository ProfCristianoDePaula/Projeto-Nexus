# 📚 PASSOS 18-27: GERENCIAMENTO COMPLETO DE CLIENTES COM CATÁLOGO DE ENDEREÇOS

## 🎯 Visão Geral da Série

Série de **10 passos progressivos** para implementar um sistema completo de gerenciamento de clientes com suporte a múltiplos endereços.

```
ANTES (PASSO 16-17):              AGORA (PASSO 18+):
┌─────────────────────┐          ┌──────────────────────────┐
│ 1 Cliente           │          │ 1 Cliente                │
│ 1 Endereço          │  ────→   │ N Endereços (Catálogo)   │
│ (Simples)           │          │ (Completo)               │
└─────────────────────┘          └──────────────────────────┘
```

---

## 📝 Índice de Passos

| Passo | Nome | Descrição | Status |
|-------|------|-----------|--------|
| **18** | **Entidade Endereco com Relação 1:N** | Criar modelo de dados para múltiplos endereços | ✅ Completo |
| **19** | **Entity Framework Configuration** | Mapear entidades para banco de dados | ✅ Completo |
| **20** | **DTOs de Endereco** | Criar DTOs para requisições/respostas | ✅ Completo |
| **21** | **GET /api/clientes/{id}** | Obter cliente por ID | 🟡 Próximo |
| **22** | **GET /api/clientes/email/{email}** | Obter cliente por email | 🟡 Próximo |
| **23** | **GET /api/clientes (Paginação)** | Listar todos os clientes com paginação | 🟡 Próximo |
| **24** | **PUT /api/clientes/{id}** | Editar dados do cliente | 🟡 Próximo |
| **25** | **DELETE /api/clientes/{id}** | Soft delete de cliente | 🟡 Próximo |
| **26** | **GET /api/clientes/buscar** | Buscar clientes por termo (em todos os campos) | 🟡 Próximo |
| **27** | **Endpoints de Endereco (CRUD)** | CRUD completo de endereços do cliente | 🟡 Próximo |

---

## 🔑 Conceitos-Chave Implementados

### PASSO 18: Design de Entidades

#### ✅ Entidade `Endereco.cs`
```csharp
public class Endereco
{
    public Guid Id { get; private set; }
    public Guid ClienteId { get; private set; }       // FK
    public TipoEndereco Tipo { get; private set; }    // Residencial, Comercial, etc
    public string Cep { get; private set; }
    public string Logradouro { get; private set; }
    public string Bairro { get; private set; }
    public string Cidade { get; private set; }
    public string Estado { get; private set; }
    public string Numero { get; private set; }
    public string? Complemento { get; private set; }
    public bool EhPrincipal { get; private set; }
    public bool Ativo { get; private set; }           // Soft Delete
    public DateTime DataCriacao { get; private set; }
    public DateTime DataAtualizacao { get; private set; }
    
    // Navegação
    public Cliente Cliente { get; private set; }
}
```

#### ✅ Enum `TipoEndereco.cs`
```csharp
public enum TipoEndereco
{
    Residencial = 0,
    Comercial = 1,
    Cobranca = 2,
    Entrega = 3,
    Outro = 4
}
```

#### ✅ Refatoração de `Cliente.cs`
```csharp
public class Cliente
{
    // ... propriedades existentes ...
    
    // NOVO: Collection de múltiplos endereços
    public ICollection<Endereco> Enderecos { get; private set; }
    
    // NOVO: Soft Delete
    public bool Ativo { get; private set; } = true;
    
    // NOVO: Auditoria
    public DateTime DataCriacao { get; private set; }
    public DateTime DataAtualizacao { get; private set; }
    
    // NOVO: Métodos de domínio
    public void AdicionarEndereco(Endereco endereco) { ... }
    public void DeletarLogicamente() { ... }
    public void Editar(string nome, string email) { ... }
}
```

---

### PASSO 19: Entity Framework Configuration

#### ✅ `EnderecoConfiguration.cs`
```csharp
public class EnderecoConfiguration : IEntityTypeConfiguration<Endereco>
{
    public void Configure(EntityTypeBuilder<Endereco> builder)
    {
        // Mapear para tabela [Enderecos]
        builder.ToTable("Enderecos");
        builder.HasKey(e => e.Id);
        
        // Propriedades simples
        builder.Property(e => e.ClienteId).IsRequired().HasColumnType("varchar(36)");
        builder.Property(e => e.Tipo).IsRequired().HasConversion<int>();
        builder.Property(e => e.Cep).IsRequired().HasColumnType("varchar(10)");
        // ... mais propriedades ...
        
        // Relacionamento 1:N
        builder
            .HasOne(e => e.Cliente)
            .WithMany(c => c.Enderecos)
            .HasForeignKey(e => e.ClienteId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Índices
        builder.HasIndex(e => new { e.ClienteId, e.Ativo })
            .HasDatabaseName("IX_Enderecos_ClienteId_Ativo");
        
        // Soft Delete Query Filter
        builder.HasQueryFilter(e => e.Ativo);
    }
}
```

#### ✅ `ClienteConfiguration.cs` (atualizado)
```csharp
// Adicionado:
builder.Property(c => c.Ativo).IsRequired().HasDefaultValue(true);
builder.Property(c => c.DataCriacao).IsRequired().HasDefaultValueSql("GETUTCDATE()");
builder.Property(c => c.DataAtualizacao).IsRequired().HasDefaultValueSql("GETUTCDATE()");
builder
    .HasMany(c => c.Enderecos)
    .WithOne(e => e.Cliente)
    .HasForeignKey(e => e.ClienteId)
    .OnDelete(DeleteBehavior.Cascade);
builder.HasQueryFilter(c => c.Ativo);
```

#### ✅ `ApplicationDbContext.cs` (atualizado)
```csharp
public DbSet<Cliente> Clientes { get; set; }
public DbSet<Endereco> Enderecos { get; set; }  // NOVO
public DbSet<RefreshToken> RefreshTokens { get; set; }
```

---

### PASSO 20: DTOs de Endereco

#### ✅ `EnderecoDtos.cs`
```csharp
// Requisições (REQUEST)
public record CriarEnderecoRequestDto(int Tipo, string Cep, ...);
public record EditarEnderecoRequestDto(int Tipo, string Cep, ...);

// Respostas (RESPONSE)
public record EnderecoResponseDto(Guid Id, string TipoNome, ...);
public record EnderecoListaDto(Guid Id, string TipoNome, ...);
public record DeletarEnderecoResponseDto(bool Sucesso, string Mensagem, ...);
```

---

## 🗄️ Diagrama de Banco de Dados (PASSO 18-19)

```sql
┌────────────────────────┐
│       Clientes         │
├────────────────────────┤
│ Id (PK)                │
│ IdentityId             │
│ NomeCompleto           │
│ Cpf (UNIQUE)           │
│ Email                  │
│ Role                   │
│ Cep (DEPRECATED)       │
│ Logradouro (DEPRECATED)│
│ Bairro (DEPRECATED)    │
│ Cidade (DEPRECATED)    │
│ Estado (DEPRECATED)    │
│ NumeroEndereco (DEP)   │
│ Ativo ✨ NEW           │
│ DataCriacao ✨ NEW     │
│ DataAtualizacao ✨ NEW │
└────────────────────────┘
         │
         │ 1:N
         │ (HasMany Enderecos)
         │
    ┌────▼─────────────────┐
    │    Enderecos ✨ NEW  │
    ├───────────────────────┤
    │ Id (PK)               │
    │ ClienteId (FK) →  ├──┤
    │ Tipo                  │
    │ Cep                   │
    │ Logradouro            │
    │ Bairro                │
    │ Cidade                │
    │ Estado                │
    │ Numero                │
    │ Complemento           │
    │ EhPrincipal           │
    │ Ativo                 │
    │ DataCriacao           │
    │ DataAtualizacao       │
    └───────────────────────┘

ÍNDICES:
─────────
• IX_Clientes_Cpf_Unico (unique)
• IX_Clientes_IdentityId_Unico (unique)
• IX_Clientes_Ativo (soft delete filtering)
• IX_Enderecos_ClienteId_Ativo
• IX_Enderecos_ClienteId_Tipo
• IX_Enderecos_ClienteId_Principal
```

---

## 🔧 Como Executar Esta Série

### Prerequisitos
```
✅ Projeto NexusEcommerce.Usuario
✅ Entity Framework Core 10
✅ C# 14
✅ .NET 10
```

### Passos Já Executados (18-20)
```
✅ PASSO 18: Criar Endereco.cs e TipoEndereco.cs
✅ PASSO 19: Criar EnderecoConfiguration.cs
✅ PASSO 20: Criar EnderecoDtos.cs
```

### Próximos Passos (21-27)
```
🟡 PASSO 21: GET /api/clientes/{id}
🟡 PASSO 22: GET /api/clientes/email/{email}
🟡 PASSO 23: GET /api/clientes?page=1&pageSize=10 (paginação)
🟡 PASSO 24: PUT /api/clientes/{id} (edição)
🟡 PASSO 25: DELETE /api/clientes/{id} (soft delete)
🟡 PASSO 26: GET /api/clientes/buscar?termo=... (busca)
🟡 PASSO 27: CRUD de enderecos (POST, PUT, DELETE, GET)
```

---

## 🚀 O Que Aprendemos

### Conceitos de DDD (Domain-Driven Design)
- ✅ Entidades com lógica de negócio encapsulada
- ✅ Value Objects (continuaremos usando Cpf)
- ✅ Relacionamentos entre agregados

### Conceitos de EF Core
- ✅ Relationships (1:N HasMany/HasOne)
- ✅ Configurations (IEntityTypeConfiguration<T>)
- ✅ Query Filters (HasQueryFilter para soft delete)
- ✅ Foreign Keys e OnDelete behaviors

### Concepts de API REST
- ✅ DTOs para requisições e respostas
- ✅ Request/Response separation
- ✅ Type safety (records de C#)

### Conceitos de Banco de Dados
- ✅ Relacionamentos foreign key
- ✅ Índices para performance
- ✅ Soft delete (Ativo = false)
- ✅ Auditoria (DataCriacao, DataAtualizacao)

---

## 📚 Arquivos Criados/Modificados

### Criados ✨
```
✨ src/NexusEcommerce.Usuario.Domain/Entities/Endereco.cs
✨ src/NexusEcommerce.Usuario.Domain/Enums/TipoEndereco.cs
✨ src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/EnderecoConfiguration.cs
✨ src/NexusEcommerce.Usuario.Application/DTOs/EnderecoDtos.cs
```

### Modificados 🔧
```
🔧 src/NexusEcommerce.Usuario.Domain/Entities/Cliente.cs
   • Adicionado Collection<Endereco> Enderecos
   • Adicionado bool Ativo (soft delete)
   • Adicionado DataCriacao, DataAtualizacao
   • Adicionado métodos: AdicionarEndereco(), DeletarLogicamente(), Editar()

🔧 src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs
   • Configuração de soft delete (Ativo)
   • Configuração de auditoria
   • Relacionamento com Enderecos

🔧 src/NexusEcommerce.Usuario.Infrastructure/Data/ApplicationDbContext.cs
   • Adicionado DbSet<Endereco> Enderecos
```

---

## ⚠️ Próximas Ações

### 1. Migration (não feito ainda)
```bash
dotnet ef migrations add Passo18_AdicionarEnderecoESoftDelete
dotnet ef database update
```

### 2. Implementar Services (PASSO 21-27)
```csharp
public interface IClienteService { }
public class ClienteService : IClienteService { }

public interface IEnderecoService { }
public class EnderecoService : IEnderecoService { }
```

### 3. Implementar Controllers (PASSO 21-27)
```csharp
[HttpGet("{id}")]                              // PASSO 21
[HttpGet("email/{email}")]                     // PASSO 22
[HttpGet]                                      // PASSO 23
[HttpPut("{id}")]                              // PASSO 24
[HttpDelete("{id}")]                           // PASSO 25
[HttpGet("buscar")]                            // PASSO 26
[HttpPost("{clienteId}/enderecos")]            // PASSO 27
```

---

## 🎓 Resumo para o Aluno

Este é um **exemplo real e completo** de como evoluir um sistema:

1. **PASSO 16-17**: Criar funcionalidade inicial (validar CEP + completar perfil)
2. **PASSO 18-20**: Expandir modelo de dados (múltiplos endereços, soft delete, auditoria)
3. **PASSO 21-27**: Implementar CRUD completo com paginação e busca

**Padrões aplicados**:
- Clean Architecture (separação de responsabilidades)
- Domain-Driven Design (lógica no domínio)
- SOLID principles (classes coesas, baixo acoplamento)
- Repository pattern (dados abstraídos)
- DTO pattern (transferência de dados)

**Tecnologias**:
- .NET 10 / C# 14
- Entity Framework Core 10
- SQL Server (ou outro provider)
- ASP.NET Core API

---

**Próximo: Vamos implementar os endpoints (PASSO 21-27)!** 🚀
