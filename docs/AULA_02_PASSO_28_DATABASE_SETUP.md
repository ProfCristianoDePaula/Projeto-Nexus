# 🎯 PASSO 28: Database Setup - Migrations e Seed de Dados

## 🎯 Objetivo

Configurar o **banco de dados SQL Server** com migrations do Entity Framework Core, criar estrutura de tabelas, índices, constraints e realizar seed inicial de dados para testes.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
├── Infrastructure/
│   └── Data/
│       ├── Migrations/
│       │   ├── 20250121_CreateClientsTable.cs     ← CRIAR (migration)
│       │   └── 20250121_CreateEndereçosTable.cs    ← CRIAR (migration)
│       │
│       └── SeedData.cs                             ← CRIAR (seed inicial)
│
└── Program.cs                                       ← MODIFICAR (registrar migrations)
```

---

## 📚 Conceito

### O que é Migration?

```text
Migration = Versionamento do Schema do BD

V1: CreateClientsTable
├─ CREATE TABLE Clientes (...)
├─ CREATE INDEX IX_Clientes_Email
└─ CREATE INDEX IX_Clientes_Cpf

V2: CreateEndereçosTable
├─ CREATE TABLE Enderecos (...)
├─ CREATE FOREIGN KEY FK_Cliente_Endereco
└─ CREATE INDEX IX_Enderecos_ClienteId

Benefícios:
✅ Versionamento do BD
✅ Histórico de mudanças
✅ Rollback automático
✅ Team collaboration
✅ CI/CD friendly
```

### Ciclo de Vida de Migrations

```text
1. Código (Entidades, DbContext)
   ↓
2. Criar Migration
   dotnet ef migrations add CreateTablesV1
   ↓
3. Revisar Migration gerada
   ├─ Up() → Criação de tabelas
   └─ Down() → Reversão
   ↓
4. Aplicar ao BD
   dotnet ef database update
   ↓
5. BD atualizado! 🎉
```

### Seed de Dados

```text
Seed = Dados iniciais para testes

População:
- Clientes de teste
- Endereços de teste
- Dados para desenvolvimento
- Dados para demonstração

Uso:
app.SeedDatabase();  // Em Program.cs
```

---

## 🔍 Detalhes

### Criar Migration

```bash
# 1. Abrir Package Manager Console
# 2. Executar:

dotnet ef migrations add CreateClientsTable \
  --project src/NexusEcommerce.Infrastructure \
  --startup-project src/NexusEcommerce.Api

# Resultado:
# ✅ Created: src/Infrastructure/Migrations/20250121000000_CreateClientsTable.cs
# ✅ Modified: src/Infrastructure/Migrations/NexusDbContextModelSnapshot.cs
```

### Arquivo Migration Gerado

```csharp
// Migrations/20250121000000_CreateClientsTable.cs
public partial class CreateClientsTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // ✅ Criação de tabelas
        migrationBuilder.CreateTable(
            name: "Clientes",
            columns: table => new
            {
                ClienteId = table.Column<Guid>(),
                Email_Valor = table.Column<string>(maxLength: 255),
                Cpf_Numero = table.Column<string>(maxLength: 14),
                Role = table.Column<string>(),
                Ativo = table.Column<bool>(nullable: false, defaultValue: true),
                DataCriacao = table.Column<DateTime>(),
                DataUltimaAtualizacao = table.Column<DateTime>()
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clientes", x => x.ClienteId);
            }
        );

        // ✅ Criar índices
        migrationBuilder.CreateIndex(
            name: "IX_Clientes_Email",
            table: "Clientes",
            column: "Email_Valor",
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "IX_Clientes_Cpf",
            table: "Clientes",
            column: "Cpf_Numero",
            unique: true
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // ✅ Reversão
        migrationBuilder.DropTable(name: "Clientes");
    }
}
```

### Aplicar Migrations

```bash
# 1. Atualizar BD com todas as migrations pendentes
dotnet ef database update \
  --project src/NexusEcommerce.Infrastructure \
  --startup-project src/NexusEcommerce.Api

# Resultado:
# ✅ Applying migration '20250121000000_CreateClientsTable'
# ✅ Applying migration '20250121000001_CreateEndereçosTable'
# ✅ Done.

# 2. Verificar estado
dotnet ef migrations list \
  --project src/NexusEcommerce.Infrastructure \
  --startup-project src/NexusEcommerce.Api
```

---

## ✅ Resultado Esperado

### BD Criado com Tabelas

```sql
-- Tabelas criadas após migration
SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo'

Resultado:
- Clientes
- Enderecos
- __EFMigrationsHistory (rastreamento de migrations)
```

### Estrutura de Clientes

```sql
-- Coluna da tabela Clientes
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Clientes'

Resultado:
ClienteId         | uniqueidentifier | NULL      | NO
Email_Valor       | nvarchar         | 255       | NO
Cpf_Numero        | nvarchar         | 14        | NO
Role              | nvarchar         | MAX       | NO
Ativo             | bit              | NULL      | NO
DataCriacao       | datetime2        | NULL      | NO
DataUltimaAtualizacao | datetime2    | NULL      | NO
```

### Índices Criados

```sql
-- Índices na tabela Clientes
SELECT INDEX_NAME, COLUMN_NAME, IS_UNIQUE
FROM INFORMATION_SCHEMA.STATISTICS
WHERE TABLE_NAME = 'Clientes'

Resultado:
PK_Clientes              | ClienteId              | YES
IX_Clientes_Email        | Email_Valor            | YES
IX_Clientes_Cpf          | Cpf_Numero             | YES
IX_Clientes_Ativo        | Ativo                  | NO
```

---

## 📝 Arquivos Completos

### 1. SeedData.cs (Seed Inicial)

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Domain.Entities;
using NexusEcommerce.Domain.ValueObjects;
using NexusEcommerce.Infrastructure.Data;

namespace NexusEcommerce.Infrastructure.Database
{
    /// <summary>
    /// Classe para popular dados iniciais no banco de dados
    /// Usada para testes e desenvolvimento
    /// </summary>
    public static class SeedData
    {
        /// <summary>
        /// Popula dados iniciais se não existirem
        /// </summary>
        public static async Task InitializeAsync(NexusDbContext context)
        {
            // ✅ Aplicar migrations automaticamente
            await context.Database.MigrateAsync();

            // ✅ Verificar se já tem dados
            if (await context.Clientes.AnyAsync())
                return;  // Dados já existem, não fazer seed

            // ✅ Criar clientes de teste
            var clientes = new List<Cliente>
            {
                // Cliente 1: Admin
                Cliente.Criar(
                    email: Email.Criar("admin@nexus.com.br"),
                    cpf: Cpf.Criar("11111111111"),
                    role: Role.Admin
                ),

                // Cliente 2: Gerente
                Cliente.Criar(
                    email: Email.Criar("gerente@nexus.com.br"),
                    cpf: Cpf.Criar("22222222222"),
                    role: Role.Gerente
                ),

                // Cliente 3: Cliente padrão
                Cliente.Criar(
                    email: Email.Criar("joao.silva@example.com"),
                    cpf: Cpf.Criar("33333333333"),
                    role: Role.Cliente
                ),

                // Cliente 4: Cliente padrão
                Cliente.Criar(
                    email: Email.Criar("maria.santos@example.com"),
                    cpf: Cpf.Criar("44444444444"),
                    role: Role.Cliente
                ),

                // Cliente 5: Cliente padrão
                Cliente.Criar(
                    email: Email.Criar("pedro.costa@example.com"),
                    cpf: Cpf.Criar("55555555555"),
                    role: Role.Cliente
                )
            };

            // ✅ Adicionar clientes
            context.Clientes.AddRange(clientes);
            await context.SaveChangesAsync();

            // ✅ Criar endereços associados
            var enderecos = new List<Endereco>
            {
                // Endereços de João
                new Endereco
                {
                    EnderecoId = Guid.NewGuid(),
                    ClienteId = clientes[2].ClienteId,
                    Rua = "Rua das Flores",
                    Numero = "123",
                    Complemento = "Apto 101",
                    Bairro = "Vila Mariana",
                    Cidade = "São Paulo",
                    Estado = "SP",
                    Cep = "04010-000",
                    Tipo = TipoEndereco.Residencial,
                    Latitude = -23.5920,
                    Longitude = -46.6452,
                    Ativo = true,
                    DataCriacao = DateTime.UtcNow,
                    DataUltimaAtualizacao = DateTime.UtcNow
                },

                // Endereço comercial de João
                new Endereco
                {
                    EnderecoId = Guid.NewGuid(),
                    ClienteId = clientes[2].ClienteId,
                    Rua = "Avenida Paulista",
                    Numero = "1000",
                    Complemento = "Sala 500",
                    Bairro = "Centro",
                    Cidade = "São Paulo",
                    Estado = "SP",
                    Cep = "01310-100",
                    Tipo = TipoEndereco.Comercial,
                    Latitude = -23.5505,
                    Longitude = -46.6333,
                    Ativo = true,
                    DataCriacao = DateTime.UtcNow,
                    DataUltimaAtualizacao = DateTime.UtcNow
                },

                // Endereço de Maria
                new Endereco
                {
                    EnderecoId = Guid.NewGuid(),
                    ClienteId = clientes[3].ClienteId,
                    Rua = "Rua Augusta",
                    Numero = "2500",
                    Complemento = null,
                    Bairro = "Consolação",
                    Cidade = "São Paulo",
                    Estado = "SP",
                    Cep = "01320-000",
                    Tipo = TipoEndereco.Residencial,
                    Latitude = -23.5527,
                    Longitude = -46.6589,
                    Ativo = true,
                    DataCriacao = DateTime.UtcNow,
                    DataUltimaAtualizacao = DateTime.UtcNow
                },

                // Endereço de Pedro
                new Endereco
                {
                    EnderecoId = Guid.NewGuid(),
                    ClienteId = clientes[4].ClienteId,
                    Rua = "Rua Oscar Freire",
                    Numero = "500",
                    Complemento = "Apto 201",
                    Bairro = "Cerqueira César",
                    Cidade = "São Paulo",
                    Estado = "SP",
                    Cep = "01426-100",
                    Tipo = TipoEndereco.Residencial,
                    Latitude = -23.5616,
                    Longitude = -46.6760,
                    Ativo = true,
                    DataCriacao = DateTime.UtcNow,
                    DataUltimaAtualizacao = DateTime.UtcNow
                }
            };

            // ✅ Adicionar endereços
            context.Enderecos.AddRange(enderecos);
            await context.SaveChangesAsync();
        }
    }
}
```

### 2. Program.cs (Modificação)

```csharp
// Program.cs - Adicionar seed na inicialização

using NexusEcommerce.Infrastructure.Database;

var builder = WebApplicationBuilder.CreateBuilder(args);

// ... outras configurações ...

var app = builder.Build();

// ✅ NOVO: Executar seed ao iniciar
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<NexusDbContext>();
    await SeedData.InitializeAsync(dbContext);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.MapControllers();

app.Run();
```

### 3. Script SQL para Verificar Dados

```sql
-- Verificar clientes criados
SELECT ClienteId, Email_Valor, Cpf_Numero, Role, Ativo
FROM Clientes
ORDER BY DataCriacao DESC;

-- Verificar endereços
SELECT EnderecoId, ClienteId, Rua, Numero, Cidade, Estado, Tipo, Ativo
FROM Enderecos
ORDER BY DataCriacao DESC;

-- Contar registros
SELECT 
    (SELECT COUNT(*) FROM Clientes) AS TotalClientes,
    (SELECT COUNT(*) FROM Enderecos) AS TotalEnderecos;
```

---

## 📋 Comandos EF Core Úteis

```bash
# 1. Criar nova migration
dotnet ef migrations add NomeDaMigration

# 2. Atualizar BD com migrations
dotnet ef database update

# 3. Reverter para migration anterior
dotnet ef database update NomeDaMigrationAnterior

# 4. Listar todas as migrations
dotnet ef migrations list

# 5. Remover migration não aplicada
dotnet ef migrations remove

# 6. Gerar script SQL (sem aplicar)
dotnet ef database script

# 7. Gerar script SQL entre versions
dotnet ef database script FromMigration ToMigration
```

---

## 💡 Por que Migrations?

1. **Versionamento**: Histórico completo de mudanças no BD
2. **Team Collaboration**: Múltiplos devs trabalhando simultaneamente
3. **CI/CD Ready**: Fácil automatizar deployment
4. **Rollback Automático**: Reverter BD a versão anterior se necessário
5. **Documentação**: Código é a documentação
6. **Segurança**: Alterações rastreáveis

---

## 📋 Checklist de Implementação

- ✅ Migrations criadas e testadas
- ✅ Tabelas criadas com estrutura correta
- ✅ Índices UNIQUE em Email e CPF
- ✅ Foreign keys configuradas
- ✅ Constraints adicionadas
- ✅ SeedData.cs implementado
- ✅ Dados iniciais populados
- ✅ Program.cs modificado para seed automático
- ✅ Dados de teste completos

---

## 🧪 Teste Prático

### Verificar BD em SQL Server

```sql
-- 1. Conectar ao SQL Server
-- Server: localhost
-- Database: NexusEcommerce

-- 2. Verificar tabelas criadas
SELECT * FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_SCHEMA = 'dbo'

-- 3. Contar clientes
SELECT COUNT(*) as TotalClientes FROM Clientes

-- 4. Ver dados de teste
SELECT TOP 10 * FROM Clientes
SELECT TOP 20 * FROM Enderecos
```

---

## 📊 Endpoints até Agora

```text
✅ PASSO 18-22: GET endpoints
✅ PASSO 23: POST /api/clientes
✅ PASSO 24: PUT /api/clientes/{id}
✅ PASSO 25: DELETE /api/clientes/{id}
✅ PASSO 26: Endpoints Endereco
✅ PASSO 27: Tratamento Avançado
✅ PASSO 28: Database Setup (ESTE PASSO)
⏳ PASSO 29: Integração de Serviços Externos
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 29: Integração de Serviços Externos (API de CEP)

Consumir API externa para validar e completar endereços baseado em CEP.

---

**Desenvolvido com ❤️ por Prof. Cristiano de Paula** | Passo 28 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

BLOCO 6 (Database): 1/2 arquivos ✅ (Database Setup + Migrations)
