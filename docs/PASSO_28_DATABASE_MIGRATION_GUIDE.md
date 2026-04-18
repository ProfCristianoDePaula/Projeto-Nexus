# 📚 PASSO 28: GUIA COMPLETO DE DATABASE MIGRATIONS

## 🎯 Objetivo
Aprender a gerenciar migrations do Entity Framework Core: criar, remover e aplicar mudanças no banco de dados.

---

## 📖 Introdução ao Conceito de Migrations

### O que é uma Migration?
Uma **migration** é um "snapshot" das mudanças no seu modelo de dados que devem ser aplicadas no banco de dados.

```
CÓDIGO C# → MIGRAÇÃO → BANCO DE DADOS
   ↓            ↓            ↓
Cliente.cs → AULA02_InitialCreate → Tabela Clientes
Endereco.cs → AddClienteAndEnderecoFields → Tabela Enderecos
```

### Analogia com Controle de Versão
Pense em migrations como commits de banco de dados:
- ✅ **Seu código**: `git add` → `git commit` → `git push`
- ✅ **Seu banco**: `dotnet ef migrations add` → `dotnet ef migrations list` → `dotnet ef database update`

---

## 🔧 PASSO A PASSO: Limpar e Criar Migrations

### PARTE 1️⃣: Verificar Status Atual

#### Passo 1.1: Ver todas as migrations existentes
```powershell
# No terminal (PowerShell), dentro da pasta do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Listar todas as migrations
dotnet ef migrations list --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

**O que vai aparecer:**
```
Build started...
Build succeeded.
20260414054224_AULA02_InitialCreate
20260414164537_AddClienteAndEnderecoFields
```

**Significado:**
- `20260414054224` = Data/Hora (14/04/2026 às 05:42:24)
- `AULA02_InitialCreate` = Nome descritivo da migration
- `20260414164537` = Nova migration criada
- `AddClienteAndEnderecoFields` = Adiciona campos ao Cliente e cria Enderecos

#### Passo 1.2: Ver o banco de dados aplicado
```powershell
# Ver qual migration está aplicada no banco
dotnet ef migrations list --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API --connection "Server=SEU_SERVIDOR;Database=SEU_BANCO;Trusted_Connection=true;"
```

---

### PARTE 2️⃣: Remover Migrations Pendentes (Se Necessário)

#### ⚠️ Quando remover?
- A migration foi criada mas NÃO foi aplicada ao banco
- A migration tem erro e precisa corrigir
- Você quer agrupar múltiplas mudanças em uma única migration

#### Passo 2.1: Remover a ÚLTIMA migration (mais seguro)
```powershell
# Remove apenas a migration mais recente
dotnet ef migrations remove --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API --force
```

**Saída esperada:**
```
Build started...
Build succeeded.
Removing migration '20260414164537_AddClienteAndEnderecoFields'.
Reverting the model snapshot.
Done.
```

**O que aconteceu:**
✅ A migration foi deletada do arquivo sistema
✅ O código gerado foi revertido
✅ O banco de dados NÃO foi afetado (porque nunca aplicamos essa migration)

#### Passo 2.2: Remover MÚLTIPLAS migrations (tenha cuidado!)
```powershell
# Remover a última migration
dotnet ef migrations remove --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API -f

# Remover outra
dotnet ef migrations remove --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API -f
```

#### Passo 2.3: Ver o que foi deletado
```powershell
# Listar novamente
dotnet ef migrations list --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

**Saída esperada (apenas a primeira migration permanece):**
```
20260414054224_AULA02_InitialCreate
```

---

### PARTE 3️⃣: Criar Nova Migration Corrigida

#### Passo 3.1: Criar a migration
```powershell
# Cria uma nova migration com o nome descritivo
dotnet ef migrations add AddClienteAndEnderecoFieldsComplete --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

**Saída esperada:**
```
Build started...
Build succeeded.
Done. To undo this action, use 'ef migrations remove'
```

**O que foi criado:**
```
📁 Migrations/
├── 20260414054224_AULA02_InitialCreate.cs
├── 20260414054224_AULA02_InitialCreate.Designer.cs
├── 20260414164600_AddClienteAndEnderecoFieldsComplete.cs      ← NOVO
├── 20260414164600_AddClienteAndEnderecoFieldsComplete.Designer.cs ← NOVO
└── ApplicationDbContextModelSnapshot.cs                          ← ATUALIZADO
```

#### Passo 3.2: Revisar a migration criada

**Abra o arquivo** (substitua a data pela sua):
```
src/NexusEcommerce.Usuario.Infrastructure/Migrations/20260414164600_AddClienteAndEnderecoFieldsComplete.cs
```

**Deve conter:**

```csharp
public override void Up(MigrationBuilder migrationBuilder)
{
    // ALTERAÇÕES NA TABELA Clientes
    migrationBuilder.AddColumn<bool>(
        name: "Ativo",
        table: "Clientes",
        type: "bit",
        nullable: false,
        defaultValue: true);

    // NOVA TABELA Enderecos
    migrationBuilder.CreateTable(
        name: "Enderecos",
        columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ClienteId = table.Column<string>(type: "varchar(36)", nullable: false),
            Tipo = table.Column<int>(type: "int", nullable: false),
            Cep = table.Column<string>(type: "varchar(10)", nullable: false),
            // ... mais campos
        },
        constraints: table => { /*...*/ });
}

public override void Down(MigrationBuilder migrationBuilder)
{
    // Reverte as mudanças (importante para rollback)
}
```

**Checklist:**
- ✅ Tabela Clientes recebe campos: `Ativo`, `DataCriacao`, `DataAtualizacao`
- ✅ Nova tabela Enderecos é criada
- ✅ FK (Foreign Key) de Enderecos → Clientes está configurada
- ✅ Índices estão criados

---

### PARTE 4️⃣: Aplicar Migration no Banco de Dados

#### Passo 4.1: Preparar string de conexão

**Abra:** `src/NexusEcommerce.Usuario.API/appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=SEU_SERVIDOR;Database=NexusEcommerce_Usuario_DB;Trusted_Connection=true;Encrypt=false;"
  }
}
```

**Substitua:**
- `SEU_SERVIDOR` = Seu SQL Server (ex: `localhost`, `.\SQLEXPRESS`, ou `seu-servidor.database.windows.net`)
- `NexusEcommerce_Usuario_DB` = Nome do banco de dados

#### Passo 4.2: Aplicar a migration
```powershell
# Aplica TODAS as migrations pendentes
dotnet ef database update --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

**Saída esperada:**
```
Build started...
Build succeeded.
info: Microsoft.EntityFrameworkCore.Database.Command[20101]
      Executed DbCommand (15ms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      CREATE TABLE [Enderecos] (...)

info: Microsoft.EntityFrameworkCore.Infrastructure[10403]
      Entity Framework Core 10.0.0 initialized 'ApplicationDbContext' using provider 'Microsoft.EntityFrameworkCore.SqlServer' with options: ...
Done.
```

#### Passo 4.3: Verificar se funcionou

**Opção A: SQL Server Management Studio (SSMS)**
```sql
-- Abra SSMS e execute:
USE NexusEcommerce_Usuario_DB;

-- Ver todas as tabelas
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo';

-- Ver estrutura da tabela Enderecos
EXEC sp_columns 'Enderecos';

-- Ver migrations aplicadas
SELECT * FROM __EFMigrationsHistory;
```

**Opção B: Via CLI**
```powershell
# Ver histórico de migrations aplicadas
dotnet ef migrations list --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

---

## 🎓 PARTE 5: Novo Item de Aula - PASSO 28

### Tópico: Entendendo o Ciclo Completo de Migrations

#### 📌 Conceito Fundamental

Uma migration é composta por **3 arquivos**:

```
📁 Migrations/
│
├── 20260414164600_AddClienteAndEnderecoFields.cs          ← CÓDIGO C#
│   └── public override void Up(MigrationBuilder mb) { }
│   └── public override void Down(MigrationBuilder mb) { }
│
├── 20260414164600_AddClienteAndEnderecoFields.Designer.cs ← SNAPSHOT DO MODELO
│   └── Descreve como o modelo ficou DEPOIS da migration
│
└── ApplicationDbContextModelSnapshot.cs                     ← ÚLTIMO ESTADO
    └── O estado final do modelo após TODAS as migrations
```

#### 🔄 Fluxo de uma Migration

```
1️⃣ VOCÊ MUDA O CÓDIGO
   └─ Adiciona campo na entidade Cliente
   └─ Cria nova entidade Endereco

2️⃣ EF CORE DETECTA MUDANÇAS
   └─ Compara modelo atual com snapshot anterior
   └─ Identifica diferenças

3️⃣ VOCÊ CRIA MIGRATION
   $ dotnet ef migrations add AddClienteFields
   └─ EF gera SQL para aplicar as mudanças
   └─ Cria arquivo de migration

4️⃣ VOCÊ APLICA NO BANCO
   $ dotnet ef database update
   └─ SQL é executado
   └─ Tabelas/colunas são criadas

5️⃣ BANCO ESTÁ SINCRONIZADO
   └─ Entidades C# ↔ Tabelas SQL ✅
```

#### 💡 Exemplo Prático - Passo a Passo Completo

**CENÁRIO:** Você quer adicionar um novo campo `Complemento` à tabela Cliente

##### Passo 1: Modificar a Entidade
```csharp
// src/NexusEcommerce.Usuario.Domain/Entities/Cliente.cs
public class Cliente
{
    public string NomeCompleto { get; private set; }
    public string Email { get; private set; }
    // ✨ NOVO CAMPO
    public string? Complemento { get; private set; }  
}
```

##### Passo 2: Modificar a Configuração
```csharp
// src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs
public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        // ... outras configurações
        
        // ✨ NOVA CONFIGURAÇÃO
        builder.Property(c => c.Complemento)
            .HasColumnType("varchar(250)")
            .IsRequired(false);  // Opcional
    }
}
```

##### Passo 3: Criar Migration
```powershell
dotnet ef migrations add AddComplementoToCliente --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

**Migration gerada automaticamente:**
```csharp
public partial class AddComplementoToCliente : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Complemento",
            table: "Clientes",
            type: "varchar(250)",
            nullable: true);  // isRequired(false) = nullable: true
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Complemento",
            table: "Clientes");
    }
}
```

##### Passo 4: Aplicar Migration
```powershell
dotnet ef database update --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

**SQL gerado e executado:**
```sql
ALTER TABLE [Clientes] 
ADD [Complemento] VARCHAR(250) NULL;
```

---

## ⚠️ Troubleshooting - Problemas Comuns

### ❌ Erro: "The model for context has pending changes"
**Causa:** Você modificou o C#, mas não criou a migration

**Solução:**
```powershell
# Crie a migration
dotnet ef migrations add NomeDaMigration --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API
```

### ❌ Erro: "Unable to create a 'DbContext' of type"
**Causa:** Não encontra appsettings.json ou string de conexão

**Solução:**
```powershell
# Certifique-se que está no diretório certo
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Ou especifique o arquivo de configuração
dotnet ef migrations add NomeMigration --project src/NexusEcommerce.Usuario.Infrastructure --startup-project src/NexusEcommerce.Usuario.API --configuration Release
```

### ❌ Erro: "Foreign key constraint failed"
**Causa:** Relationship entre tabelas não configurada corretamente

**Solução:** Revise o EnderecoConfiguration
```csharp
builder
    .HasOne(e => e.Cliente)
    .WithMany(c => c.Enderecos)
    .HasForeignKey(e => e.ClienteId)
    .OnDelete(DeleteBehavior.Cascade)  // ← Importante!
    .IsRequired();
```

---

## 📋 Checklist Final

- ✅ Migrations anteriores removidas com sucesso
- ✅ Nova migration criada sem erros
- ✅ Arquivo de migration contém SQL correto (reviewed)
- ✅ Migration aplicada ao banco de dados
- ✅ Tabela Clientes tem campos: Ativo, DataCriacao, DataAtualizacao
- ✅ Tabela Enderecos criada com:
  - PK: Id (Guid)
  - FK: ClienteId
  - Índices: ClienteId_Ativo, ClienteId_Tipo, ClienteId_Principal
  - Query Filter: automaticamente filtra Ativo=true
- ✅ Entidades C# ↔ Banco de dados sincronizados ✅

---

## 🚀 Próximos Passos

Agora que o banco está pronto, vamos:
1. **PASSO 29:** Testes de Integração - Testar todos os 11 endpoints
2. **PASSO 30:** Seed de Dados - Preencher banco com dados de teste
3. **PASSO 31:** Postman Collection - Documentar API para testes manuais

---

## 📚 Referências Rápidas

| Comando | O que faz |
|---------|----------|
| `dotnet ef migrations add NomeMigration` | Cria nova migration baseada em mudanças no modelo |
| `dotnet ef migrations remove` | Remove a última migration (ANTES de aplicar no banco) |
| `dotnet ef migrations list` | Lista todas as migrations |
| `dotnet ef database update` | Aplica TODAS as migrations pendentes |
| `dotnet ef database update NomeMigration` | Volta para migration específica (com Down) |
| `dotnet ef database drop` | ⚠️ DELETABANCODADOS! (cuidado em prod) |

---

**Criado em:** 14/04/2026
**Versão:** .NET 10 / C# 14
**Status:** ✅ Produção-Pronto
