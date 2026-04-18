using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusEcommerce.Usuario.Infrastructure.Entities;

namespace NexusEcommerce.Usuario.Infrastructure.Data.Configurations;

/// <summary>
/// Configuração EF Core para a entidade RefreshToken.
/// 
/// Esta classe define como a entidade RefreshToken é mapeada para o banco de dados:
/// - Propriedades e seus tipos SQL
/// - Chave primária e foreign keys
/// - Índices para performance
/// - Constraints e validações
/// - Relacionamentos (1:N com IdentityUser)
/// 
/// Padrão: IEntityTypeConfiguration<RefreshToken>
/// - Separação de responsabilidades (cada entidade tem sua configuração)
/// - Descoberta automática via ApplyConfigurationsFromAssembly
/// - Não polui o OnModelCreating do DbContext
/// 
/// Uso: Aplicada automaticamente pelo ApplicationDbContext
/// protected override void OnModelCreating(ModelBuilder builder)
/// {
///     base.OnModelCreating(builder);
///     builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
/// }
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    /// <summary>
    /// Configura o mapeamento da entidade RefreshToken para a tabela no banco de dados.
    /// 
    /// Esta é a única método que precisa ser implementado de IEntityTypeConfiguration.
    /// 
    /// O objeto EntityTypeBuilder<RefreshToken> fornece a API Fluent para configurar:
    /// - Propriedades (tipos, tamanho, restrições)
    /// - Chaves (primária e estrangeira)
    /// - Índices
    /// - Relacionamentos
    /// - Nome da tabela
    /// - Constraints
    /// </summary>
    /// <param name="builder">
    /// EntityTypeBuilder<RefreshToken> para configurar a entidade.
    /// 
    /// Exemplo de uso:
    /// builder.HasKey(rt => rt.Id);  // Configura Id como PK
    /// builder.Property(rt => rt.Token).IsRequired();  // Token obrigatório
    /// </param>
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        // ════════════════════════════════════════════════════════════════════════════
        // 1. NOME DA TABELA
        // ════════════════════════════════════════════════════════════════════════════
        
        // Define o nome da tabela no banco de dados
        // Por padrão, EF Core usaria "RefreshTokens" (pluralizado)
        // Explícito: deixa claro a intenção
        builder.ToTable("RefreshTokens");

        // ════════════════════════════════════════════════════════════════════════════
        // 2. CHAVE PRIMÁRIA
        // ════════════════════════════════════════════════════════════════════════════
        
        // Configura Id como chave primária (PK)
        // Id é Guid (UNIQUEIDENTIFIER no SQL Server)
        // Será preenchido automaticamente pelo banco via DEFAULT
        builder.HasKey(rt => rt.Id);

        // Configura propriedade Id especificamente
        // HasDefaultValueSql: O banco gera um novo GUID ao inserir
        // Se não especificar DefaultValueSql, EF Core teria que gerar no C#
        // Deixar o banco gerar é mais seguro (evita colisão)
        builder.Property(rt => rt.Id)
            .HasDefaultValueSql("NEWID()");  // SQL Server: gera novo GUID

        // ════════════════════════════════════════════════════════════════════════════
        // 3. FOREIGN KEY - RELACIONAMENTO COM IDENTITY USER
        // ════════════════════════════════════════════════════════════════════════════
        
        // Configura IdentityUserId como propriedade
        // string: FK que referencia AspNetUsers.Id
        // IsRequired(): obrigatório (NOT NULL no SQL)
        // HasMaxLength(450): AspNetUsers.Id padrão do .NET Identity é nvarchar(450)
        // IMPORTANTE: Deve ser EXATAMENTE igual ao tamanho da coluna principal em AspNetUsers.Id
        builder.Property(rt => rt.IdentityUserId)
            .IsRequired()
            .HasMaxLength(450);

        // Configura relacionamento 1:N
        // Um IdentityUser pode ter muitos RefreshTokens
        // Múltiplos dispositivos, múltiplas sessões
        // 
        // HasOne<IdentityUser>(): um RefreshToken pertence a UM IdentityUser
        // WithMany(): um IdentityUser pode ter MUITOS RefreshTokens
        // HasForeignKey: qual propriedade é a FK (IdentityUserId)
        // OnDelete(DeleteBehavior.Cascade): se usuário é deletado, tokens também
        builder.HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(rt => rt.IdentityUserId)
            .OnDelete(DeleteBehavior.Cascade);

        // ════════════════════════════════════════════════════════════════════════════
        // 4. TOKEN (Propriedade Crítica)
        // ════════════════════════════════════════════════════════════════════════════
        
        // Configura a propriedade Token
        // Token é a string aleatória (32 bytes em Base64 = ~43-44 caracteres)
        // IsRequired(): obrigatório (NOT NULL)
        // HasMaxLength(500): margem de segurança (real são ~44 caracteres)
        builder.Property(rt => rt.Token)
            .IsRequired()
            .HasMaxLength(500);

        // Índice UNIQUE em Token
        // Motivo: buscar/validar token deve ser rápido
        // UNIQUE: garante que não há dois tokens iguais (teoricamente impossível, mas seguro)
        // Performance: SELECT WHERE Token = @token é muito mais rápido com índice
        // Sem índice: full table scan (lento com muitos registros)
        builder.HasIndex(rt => rt.Token)
            .IsUnique()
            .HasDatabaseName("IX_RefreshTokens_Token");

        // ════════════════════════════════════════════════════════════════════════════
        // 5. DATAS DE CONTROLE
        // ════════════════════════════════════════════════════════════════════════════
        
        // Configura CriadoEm
        // DateTime em UTC (melhor que local time)
        // IsRequired(): obrigatório
        // HasDefaultValueSql("GETUTCDATE()"): banco gera automaticamente
        // Vantagem: mesmo se aplicação enviar tempo errado, banco registra corretamente
        builder.Property(rt => rt.CriadoEm)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");

        // Índice em CriadoEm
        // Motivo: facilita limpeza de tokens antigos (batch job)
        // Permite encontrar rapidamente tokens criados há mais de 7 dias
        builder.HasIndex(rt => rt.CriadoEm)
            .HasDatabaseName("IX_RefreshTokens_CriadoEm");

        // Configura ExpiraEm
        // DateTime em UTC
        // IsRequired(): obrigatório (sempre tem data de expiração)
        // SEM DefaultValueSql: deve ser calculado na aplicação
        // Motivo: expiração é sempre CriadoEm + 7 dias (lógica de negócio)
        builder.Property(rt => rt.ExpiraEm)
            .IsRequired();

        // Índice em ExpiraEm
        // Motivo: encontrar tokens expirados para limpeza
        // Permite query: WHERE ExpiraEm < GETUTCDATE()
        builder.HasIndex(rt => rt.ExpiraEm)
            .HasDatabaseName("IX_RefreshTokens_ExpiraEm");

        // Configura RevogadoEm
        // DateTime? em UTC (nullable, porque nem sempre é revogado)
        // Sem IsRequired(): nullable (permite NULL)
        // SEM DefaultValue: NULL = ainda não foi revogado
        builder.Property(rt => rt.RevogadoEm)
            .HasColumnType("DATETIME2");

        // ════════════════════════════════════════════════════════════════════════════
        // 6. FLAGS DE CONTROLE
        // ════════════════════════════════════════════════════════════════════════════
        
        // Configura Revogado
        // bool: true = revogado (não funciona mais), false = ativo
        // IsRequired(): obrigatório (sempre tem um valor)
        // HasDefaultValue(false): novos tokens começam ATIVOS
        builder.Property(rt => rt.Revogado)
            .IsRequired()
            .HasDefaultValue(false);

        // Índice em (IdentityUserId, Revogado)
        // Motivo: encontrar tokens ATIVOS de um usuário
        // Muito comum em: "logout de todas as sessões" = marcar todos como revogado
        // Query: WHERE IdentityUserId = @userId AND Revogado = false
        builder.HasIndex(rt => new { rt.IdentityUserId, rt.Revogado })
            .HasDatabaseName("IX_RefreshTokens_IdentityUserId_Revogado");

        // ════════════════════════════════════════════════════════════════════════════
        // 7. AUDITORIA (IP e User-Agent)
        // ════════════════════════════════════════════════════════════════════════════
        
        // Configura IpOrigem
        // string? (nullable, pode não ter IP)
        // HasMaxLength(45): IPv6 máximo é ~39 caracteres, mais margem
        // Sem IsRequired(): opcional (não todas as requisições terão IP)
        // Uso: auditoria (de onde veio o login), detecção de anomalias
        builder.Property(rt => rt.IpOrigem)
            .HasMaxLength(45);

        // Configura UserAgent
        // string? (nullable, pode não ter User-Agent)
        // HasMaxLength(500): User-Agent pode ser longo (strings de navegador)
        // Sem IsRequired(): opcional
        // Uso: auditoria (qual app/navegador fez login), detecção de ataque
        // Exemplo: "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36..."
        builder.Property(rt => rt.UserAgent)
            .HasMaxLength(500);

        // ════════════════════════════════════════════════════════════════════════════
        // 8. RESUMO DO SCHEMA SQL RESULTANTE
        // ════════════════════════════════════════════════════════════════════════════
        
        // SQL Server criará tabela como:
        // 
        // CREATE TABLE [RefreshTokens] (
        //     [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT (NEWID()),
        //     [IdentityUserId] NVARCHAR(128) NOT NULL,
        //     [Token] NVARCHAR(500) NOT NULL,
        //     [CriadoEm] DATETIME2 NOT NULL DEFAULT (GETUTCDATE()),
        //     [ExpiraEm] DATETIME2 NOT NULL,
        //     [Revogado] BIT NOT NULL DEFAULT 0,
        //     [RevogadoEm] DATETIME2 NULL,
        //     [IpOrigem] NVARCHAR(45) NULL,
        //     [UserAgent] NVARCHAR(500) NULL,
        //     
        //     CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        //     CONSTRAINT [FK_RefreshTokens_AspNetUsers_IdentityUserId] 
        //         FOREIGN KEY ([IdentityUserId]) REFERENCES [AspNetUsers]([Id]) 
        //         ON DELETE CASCADE
        // );
        // 
        // CREATE UNIQUE INDEX [IX_RefreshTokens_Token] ON [RefreshTokens]([Token]);
        // CREATE INDEX [IX_RefreshTokens_CriadoEm] ON [RefreshTokens]([CriadoEm]);
        // CREATE INDEX [IX_RefreshTokens_ExpiraEm] ON [RefreshTokens]([ExpiraEm]);
        // CREATE INDEX [IX_RefreshTokens_IdentityUserId_Revogado] 
        //     ON [RefreshTokens]([IdentityUserId], [Revogado]);
        
        // ════════════════════════════════════════════════════════════════════════════
        // 9. PERFORMANCE - POR QUE ESSES ÍNDICES?
        // ════════════════════════════════════════════════════════════════════════════
        
        // TokenService.ValidarRefreshTokenAsync(token, identityId):
        //   WHERE Token = @token AND IdentityUserId = @identityId
        //   → USA: IX_RefreshTokens_Token (mais seletivo)
        //   → Muito rápido: encontra 1 token único
        //
        // TokenService.RevogarRefreshTokenAsync(token, identityId):
        //   WHERE Token = @token AND IdentityUserId = @identityId
        //   → USA: IX_RefreshTokens_Token
        //   → Rápido: encontra token, marca revogado
        //
        // Limpeza em batch (futura):
        //   WHERE IdentityUserId = @userId AND Revogado = false
        //   → USA: IX_RefreshTokens_IdentityUserId_Revogado
        //   → Rápido: encontra tokens ativos de um usuário
        //
        // Limpeza de expirados (futura):
        //   WHERE ExpiraEm < GETUTCDATE()
        //   → USA: IX_RefreshTokens_ExpiraEm
        //   → Rápido: encontra tokens expirados
    }
}
