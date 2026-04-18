# 🎯 PASSO 09: Configuração Entity Framework - Endereco

## 🎯 Objetivo

Configurar o mapeamento da entidade `Endereco` usando **Entity Framework Core Fluent API**, especificando propriedades, índices, índices compostos para otimizar buscas por CEP/Cidade, e o lado `Endereco` do relacionamento 1:N com `Cliente`. Esta configuração garante que a tabela seja criada corretamente no banco de dados.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Infrastructure/
    └── Data/
        └── Configurations/
            └── EnderecoConfiguration.cs    ← CRIAR (nova classe)
```

---

## 📚 Conceito

### O que é uma Configuração de Endereco?

Similar ao PASSO 08, mas focado em:

- Mapeamento dos campos de endereço (Rua, Numero, Cidade, etc)
- Índices para buscas por CEP ou Cidade
- Configuração do lado `Endereco` da relação 1:N
- Propriedades opcionais vs obrigatórias

### Estrutura de Endereco

```text
┌────────────────────────────────┐
│    EnderecoConfiguration.cs    │
├────────────────────────────────┤
│ Implements                     │
│ IEntityTypeConfiguration<...>  │
│                                │
│ Method: Configure()            │
│  ├─ HasKey (EnderecoId)        │
│  ├─ ToTable ("Enderecos")      │
│  ├─ Property for each field    │
│  ├─ HasIndex for CEP/Cidade    │
│  ├─ WithOne(Cliente)           │
│  └─ HasQueryFilter (soft del)  │
└────────────────────────────────┘
```

### Propriedades a Configurar

| Propriedade | Tipo | Requerido | Comentário |
|------------|------|----------|-----------|
| EnderecoId | Guid | ✅ | PK, gerado automaticamente |
| ClienteId | Guid | ✅ | FK, obrigatório (1:N) |
| Tipo | Enum | ✅ | TipoEndereco: Residencial, Comercial, Outro |
| Rua | string | ✅ | Nome da rua (até 100) |
| Numero | string | ✅ | Número (até 20, s/d é `S/N`) |
| Complemento | string | ❌ | Apto, sala, etc. |
| Bairro | string | ✅ | Bairro (até 50) |
| Cidade | string | ✅ | Cidade (até 50) |
| Estado | string | ✅ | UF, 2 caracteres |
| Cep | string | ✅ | Apenas números, 8 dígitos |
| Latitude | decimal? | ❌ | GPS, opcional |
| Longitude | decimal? | ❌ | GPS, opcional |
| DataCriacao | DateTime | ✅ | UTC |
| DataUltimaAtualizacao | DateTime | ✅ | UTC |
| Ativo | bool | ✅ | Soft delete |
| Cliente (navegação) | virtual | ✅ | Lazy loading |

---

## 🔍 Detalhes

### Índices Recomendados para Endereco

```text
┌─────────────────────────────────────────────┐
│         Índices de Performance              │
├─────────────────────────────────────────────┤
│ 1. IX_Enderecos_ClienteId (FK)              │
│    → Buscar todos os endereços de um cliente│
│                                             │
│ 2. IX_Enderecos_Cep (único por cliente)     │
│    → Buscar por CEP                         │
│                                             │
│ 3. IX_Enderecos_Tipo                        │
│    → Endereços por tipo (Residencial, etc)  │
│                                             │
│ 4. IX_Enderecos_Ativo                       │
│    → Filtrar apenas endereços ativos        │
│                                             │
│ 5. IX_Enderecos_Cidade_Estado               │
│    → Buscar todos de uma cidade             │
│                                             │
│ 6. IX_Enderecos_Cliente_Tipo                │
│    → Buscar endereço específico de um tipo  │
│       do cliente                            │
└─────────────────────────────────────────────┘
```

### Exemplo de Índices Compostos

```csharp
// Índice simples
builder.HasIndex(e => e.Cep);

// Índice composto (múltiplas colunas)
builder.HasIndex(e => new { e.ClienteId, e.Tipo })
    .HasName("IX_Enderecos_Cliente_Tipo");

// Índice para filtro comum
builder.HasIndex(e => new { e.Ativo, e.ClienteId })
    .HasName("IX_Enderecos_Ativo_Cliente");
```

---

## 💡 Por que?

1. **Busca Eficiente**: Índices em CEP, Cidade, Estado permitem queries rápidas
2. **Índices Compostos**: `(ClienteId, Tipo)` é perfeito para "qual é o endereço residencial deste cliente?"
3. **Soft Delete Filtrado**: Índice em `Ativo` acelera o query filter global
4. **Validações de Tamanho**: Garante que dados não excedam limite SQL
5. **Relacionamento Declarado**: FK é criada corretamente no banco
6. **Opcionais Declarados**: `Latitude/Longitude` podem ser NULL

---

## ✅ Resultado Esperado

### Tabela SQL Resultante

```sql
CREATE TABLE Enderecos (
    EnderecoId UNIQUEIDENTIFIER PRIMARY KEY,
    ClienteId UNIQUEIDENTIFIER NOT NULL,
    Tipo INT NOT NULL,
    Rua NVARCHAR(100) NOT NULL,
    Numero NVARCHAR(20) NOT NULL,
    Complemento NVARCHAR(100),
    Bairro NVARCHAR(50) NOT NULL,
    Cidade NVARCHAR(50) NOT NULL,
    Estado NVARCHAR(2) NOT NULL,
    Cep NVARCHAR(8) NOT NULL,
    Latitude DECIMAL(9,6),
    Longitude DECIMAL(9,6),
    DataCriacao DATETIME2 NOT NULL,
    DataUltimaAtualizacao DATETIME2 NOT NULL,
    Ativo BIT NOT NULL DEFAULT 1,
    
    CONSTRAINT FK_Enderecos_Clientes 
        FOREIGN KEY (ClienteId) REFERENCES Clientes(ClienteId) ON DELETE CASCADE
);

-- Índices
CREATE INDEX IX_Enderecos_ClienteId ON Enderecos(ClienteId);
CREATE INDEX IX_Enderecos_Cep ON Enderecos(Cep);
CREATE INDEX IX_Enderecos_Tipo ON Enderecos(Tipo);
CREATE INDEX IX_Enderecos_Ativo ON Enderecos(Ativo);
CREATE INDEX IX_Enderecos_Cidade_Estado ON Enderecos(Cidade, Estado);
CREATE INDEX IX_Enderecos_Cliente_Tipo ON Enderecos(ClienteId, Tipo);
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `EnderecoConfiguration.cs` criado em `Infrastructure/Data/Configurations/`
- ✅ Implementa `IEntityTypeConfiguration<Endereco>`
- ✅ Método `Configure()` define HasKey e ToTable
- ✅ Todas as propriedades estão configuradas com IsRequired/HasMaxLength conforme necessário
- ✅ Propriedades opcionais (Complemento, Latitude, Longitude) permitidas como NULL
- ✅ Índices estão definidos: ClienteId (FK), Cep, Tipo, Ativo, Cidade_Estado, Cliente_Tipo
- ✅ Relacionamento WithOne(Cliente) está configurado
- ✅ DeleteBehavior mantém o Cascade do lado Cliente
- ✅ Classe compila sem erros

---

## 📄 Arquivo Completo

### EnderecoConfiguration.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusEcommerce.Domain.Entities;

namespace NexusEcommerce.Infrastructure.Data.Configurations
{
    /// <summary>
    /// Configuração do mapeamento Entity Framework Core para a entidade Endereco
    /// Define chaves, índices, propriedades obrigatórias, e o relacionamento com Cliente
    /// </summary>
    public class EnderecoConfiguration : IEntityTypeConfiguration<Endereco>
    {
        /// <summary>
        /// Configura como a entidade Endereco é mapeada para o banco de dados
        /// </summary>
        public void Configure(EntityTypeBuilder<Endereco> builder)
        {
            // ============================================================================
            // 1. CHAVE PRIMÁRIA
            // ============================================================================
            builder.HasKey(e => e.EnderecoId);

            // ============================================================================
            // 2. NOME DA TABELA
            // ============================================================================
            builder.ToTable("Enderecos");

            // ============================================================================
            // 3. CHAVE ESTRANGEIRA - ClienteId
            // ============================================================================
            builder.Property(e => e.ClienteId)
                .IsRequired()
                .HasComment("Chave estrangeira para o Cliente proprietário");

            // ============================================================================
            // 4. TIPO DE ENDEREÇO (Enum)
            // ============================================================================
            builder.Property(e => e.Tipo)
                .HasConversion<int>()  // Armazena como INT (0=Residencial, 1=Comercial, 2=Outro)
                .IsRequired()
                .HasComment("Tipo do endereço (0=Residencial, 1=Comercial, 2=Outro)");

            // ============================================================================
            // 5. DADOS DE ENDEREÇO - OBRIGATÓRIOS
            // ============================================================================
            builder.Property(e => e.Rua)
                .IsRequired()
                .HasMaxLength(100)
                .HasComment("Nome da rua ou avenida");

            builder.Property(e => e.Numero)
                .IsRequired()
                .HasMaxLength(20)
                .HasComment("Número do endereço (ex: 123, S/N, etc)");

            builder.Property(e => e.Bairro)
                .IsRequired()
                .HasMaxLength(50)
                .HasComment("Nome do bairro");

            builder.Property(e => e.Cidade)
                .IsRequired()
                .HasMaxLength(50)
                .HasComment("Nome da cidade");

            builder.Property(e => e.Estado)
                .IsRequired()
                .HasMaxLength(2)
                .HasComment("Unidade Federativa (UF) - 2 caracteres");

            builder.Property(e => e.Cep)
                .IsRequired()
                .HasMaxLength(8)
                .HasComment("CEP apenas com números, 8 dígitos");

            // ============================================================================
            // 6. DADOS DE ENDEREÇO - OPCIONAIS
            // ============================================================================
            builder.Property(e => e.Complemento)
                .HasMaxLength(100)
                .IsRequired(false)  // Nullable
                .HasComment("Complemento: apto, sala, bloco, etc");

            builder.Property(e => e.Latitude)
                .HasPrecision(9, 6)  // 9 dígitos totais, 6 casas decimais
                .IsRequired(false)  // Nullable
                .HasComment("Latitude GPS (opcional)");

            builder.Property(e => e.Longitude)
                .HasPrecision(9, 6)
                .IsRequired(false)  // Nullable
                .HasComment("Longitude GPS (opcional)");

            // ============================================================================
            // 7. PROPRIEDADES DE AUDITORIA
            // ============================================================================
            builder.Property(e => e.DataCriacao)
                .IsRequired()
                .HasComment("Data de criação do endereço em UTC");

            builder.Property(e => e.DataUltimaAtualizacao)
                .IsRequired()
                .HasComment("Data da última atualização em UTC");

            // ============================================================================
            // 8. SOFT DELETE
            // ============================================================================
            builder.Property(e => e.Ativo)
                .IsRequired()
                .HasDefaultValue(true)
                .HasComment("Indica se o endereço está ativo (true) ou deletado logicamente (false)");

            // ============================================================================
            // 9. ÍNDICES SIMPLES PARA PERFORMANCE
            // ============================================================================

            // Índice em FK (permite buscar todos os endereços de um cliente rapidamente)
            builder.HasIndex(e => e.ClienteId, "IX_Enderecos_ClienteId")
                .HasComment("Buscar endereços por cliente");

            // Índice em CEP (permite buscar endereços por CEP)
            builder.HasIndex(e => e.Cep, "IX_Enderecos_Cep")
                .HasComment("Buscar endereço por CEP");

            // Índice em Tipo (agrupa endereços por tipo: residencial, comercial)
            builder.HasIndex(e => e.Tipo, "IX_Enderecos_Tipo")
                .HasComment("Buscar endereços por tipo");

            // Índice em Ativo (usado pelo global query filter para soft delete)
            builder.HasIndex(e => e.Ativo, "IX_Enderecos_Ativo")
                .HasComment("Filtrar endereços ativos/inativos");

            // ============================================================================
            // 10. ÍNDICES COMPOSTOS PARA QUERIES COMUNS
            // ============================================================================

            // Índice composto: Cidade + Estado (buscar endereços de uma região)
            builder.HasIndex(e => new { e.Cidade, e.Estado }, "IX_Enderecos_Cidade_Estado")
                .HasComment("Buscar endereços por cidade/estado");

            // Índice composto: Cliente + Tipo
            // Pergunta comum: "Qual é o endereço residencial deste cliente?"
            builder.HasIndex(e => new { e.ClienteId, e.Tipo }, "IX_Enderecos_Cliente_Tipo")
                .HasComment("Buscar endereço específico por cliente e tipo");

            // Índice composto: Cliente + Ativo (queries filtradas)
            builder.HasIndex(e => new { e.ClienteId, e.Ativo }, "IX_Enderecos_Cliente_Ativo")
                .HasComment("Buscar endereços ativos de um cliente");

            // ============================================================================
            // 11. RELACIONAMENTO 1:N COM CLIENTE (lado Endereco)
            // ============================================================================

            // Esta configuração é complementar à feita em ClienteConfiguration.cs
            // Ambas as configurações devem ser consistentes
            builder.HasOne(e => e.Cliente)
                .WithMany(c => c.Enderecos)
                .HasForeignKey(e => e.ClienteId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasComment("Um endereço pertence a um cliente. FK garante integridade. ON DELETE CASCADE.");

            // ============================================================================
            // 12. NAVEGAÇÃO LAZY LOADING
            // ============================================================================

            // A propriedade Cliente é virtual em Endereco
            // Isso permite que o EF use proxy para lazy loading
            // Quando acessamos endereco.Cliente, o EF carrega automaticamente se configurado
        }
    }
}
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 10: Query Filters (Global Soft Delete)

No próximo passo, configuraremos **query filters globais** no DbContext para que todas as queries filtrem automaticamente endereços inativos (Ativo = false).

**Arquivo a Criar**: `AULA_02_PASSO_10_QUERY_FILTERS.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 09 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Implementar a configuração e registrá-la no DbContext (PASSO 11).
