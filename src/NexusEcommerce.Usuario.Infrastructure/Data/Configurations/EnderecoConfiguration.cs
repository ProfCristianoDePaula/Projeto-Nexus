using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Domain.Enums;

namespace NexusEcommerce.Usuario.Infrastructure.Data.Configurations;

/// <summary>
/// PASSO 19: Entity Framework Configuration para Endereco
/// 
/// Responsabilidades:
/// 1. Mapear propriedades para colunas no banco
/// 2. Definir tipos de dados SQL
/// 3. Configurar índices para performance
/// 4. Definir relacionamento 1:N com Cliente
/// 5. Soft delete filtering (para ignorar Ativo=false)
/// 
/// PADRÃO: Fluent API
/// ───────────────
/// O IEntityTypeConfiguration<T> é mais limpo que DbContext.OnModelCreating
/// porque mantém a configuração da entidade próxima dela.
/// 
/// COMO FUNCIONA:
/// ───────────────
/// No ApplicationDbContext.OnModelCreating(), o EF Core chama:
///     builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
/// 
/// Isso automaticamente descobre esta classe e aplica todas as configurações.
/// 
/// BENEFÍCIO: Separação de responsabilidades
/// ─────────────────────────────────────────
/// Cada entidade tem sua própria configuração:
/// • ClienteConfiguration.cs → Configurações de Cliente
/// • EnderecoConfiguration.cs → Configurações de Endereco
/// • ... (outras entidades)
/// 
/// Isso torna o código mais organizado e fácil de manter.
/// </summary>
public class EnderecoConfiguration : IEntityTypeConfiguration<Endereco>
{
    public void Configure(EntityTypeBuilder<Endereco> builder)
    {
        // Mapear para tabela SQL [Enderecos]
        builder.ToTable("Enderecos");

        // Chave primária
        builder.HasKey(e => e.Id);

        // PROPRIEDADES SIMPLES
        // ────────────────────

        // ClienteId: Chave estrangeira
        // uniqueidentifier no SQL (GUID nativo do SQL Server)
        // EF Core mapeia Guid do C# para uniqueidentifier automaticamente
        builder.Property(e => e.ClienteId)
            .IsRequired();

        // Tipo: TipoEndereco (enum armazenado como int)
        // 0=Residencial, 1=Comercial, 2=Cobranca, 3=Entrega, 4=Outro
        builder.Property(e => e.Tipo)
            .IsRequired()
            .HasConversion<int>();

        // CEP: Sempre presente, validado
        builder.Property(e => e.Cep)
            .IsRequired()
            .HasColumnType("varchar(10)");

        // Logradouro (rua, avenida, etc)
        builder.Property(e => e.Logradouro)
            .IsRequired()
            .HasColumnType("varchar(200)");

        // Bairro
        builder.Property(e => e.Bairro)
            .IsRequired()
            .HasColumnType("varchar(100)");

        // Cidade
        builder.Property(e => e.Cidade)
            .IsRequired()
            .HasColumnType("varchar(100)");

        // Estado (UF): 2 caracteres
        builder.Property(e => e.Estado)
            .IsRequired()
            .HasColumnType("char(2)");

        // Número do imóvel
        builder.Property(e => e.Numero)
            .IsRequired()
            .HasColumnType("varchar(10)");

        // Complemento: Opcional (Apto, Sala, etc)
        builder.Property(e => e.Complemento)
            .HasColumnType("varchar(100)");

        // EhPrincipal: Flag para endereço padrão
        builder.Property(e => e.EhPrincipal)
            .IsRequired()
            .HasDefaultValue(false);

        // Ativo: Soft Delete
        // false = deletado, true = ativo (nunca realmente removido do banco)
        builder.Property(e => e.Ativo)
            .IsRequired()
            .HasDefaultValue(true);

        // DataCriacao: Timestamp de auditoria
        builder.Property(e => e.DataCriacao)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // DataAtualizacao: Timestamp de auditoria
        builder.Property(e => e.DataAtualizacao)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // RELACIONAMENTOS
        // ───────────────

        // Relacionamento 1:N (Um Cliente tem muitos Enderecos)
        // 
        // ClienteId → Cliente.Id (Foreign Key)
        // OnDelete: Cascade (se cliente é deletado, endereços também são)
        // 
        // IMPORTANTE: Aqui usamos CASCADE física, mas os endereços também
        // têm seu próprio Ativo=false (soft delete), então temos proteção dupla:
        // 1. Soft delete no nível da entidade (Ativo = false)
        // 2. Cascade no nível de FK (se necessário hard delete)
        builder
            .HasOne(e => e.Cliente)
            .WithMany(c => c.Enderecos)
            .HasForeignKey(e => e.ClienteId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        // ÍNDICES
        // ───────

        // Índice: ClienteId + Ativo
        // Usado em queries como: "Listar todos os endereços ativos de um cliente"
        builder.HasIndex(e => new { e.ClienteId, e.Ativo })
            .HasDatabaseName("IX_Enderecos_ClienteId_Ativo");

        // Índice: ClienteId + Tipo
        // Usado em queries como: "Pegar endereço de entrega principal de um cliente"
        builder.HasIndex(e => new { e.ClienteId, e.Tipo })
            .HasDatabaseName("IX_Enderecos_ClienteId_Tipo");

        // Índice: ClienteId + EhPrincipal
        // Usado em queries como: "Pegar endereço principal de um cliente"
        builder.HasIndex(e => new { e.ClienteId, e.EhPrincipal })
            .HasDatabaseName("IX_Enderecos_ClienteId_Principal");

        // QUERY FILTERS (Global Filters)
        // ──────────────────────────────
        // 
        // Esta é uma funcionalidade PODEROSA do EF Core:
        // 
        // Quando você faz uma query, AUTOMATICAMENTE filtra por Ativo=true
        // Exemplo:
        //
        //   var enderecos = context.Enderecos.ToList();
        //   // SQL gerado: WHERE Ativo = 1
        //
        // Você NÃO precisa escrever .Where(e => e.Ativo) em cada query!
        //
        // Se você REALMENTE precisa de deletados, use: .IgnoreQueryFilters()
        //
        //   var enderecosComDeletedos = context.Enderecos
        //       .IgnoreQueryFilters()
        //       .ToList();
        //
        // BENEFÍCIO: Segurança por padrão, evita mostrar dados deletados acidentalmente
        builder.HasQueryFilter(e => e.Ativo);
    }
}
