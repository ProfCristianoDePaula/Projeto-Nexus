# 🎯 PASSO 10: Query Filters - Filtro Global de Soft Delete

## 🎯 Objetivo

Configurar **Query Filters globais** no Entity Framework Core para que todas as queries (`SELECT`, `UPDATE`, `DELETE`) filtrem automaticamente registros inativos (`Ativo = false`). Isso garante que **nunca retornaremos ou modificaremos dados deletados logicamente** sem intenção explícita.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Infrastructure/
    └── Data/
        └── Extensions/
            └── QueryFilterExtensions.cs    ← CRIAR (métodos de extensão)
```

---

## 📚 Conceito

### O que é um Query Filter?

Um **Query Filter** é uma predicate (expressão Lambda) que é **aplicada automaticamente** a todas as queries de uma entidade:

```csharp
// SEM Query Filter:
var clientes = await _context.Clientes.ToListAsync();
// ❌ Retorna TODOS os clientes, incluindo deletados

// COM Query Filter:
modelBuilder.Entity<Cliente>()
    .HasQueryFilter(c => c.Ativo);

var clientes = await _context.Clientes.ToListAsync();
// ✅ Retorna APENAS clientes ativos automaticamente
```

### Como Funciona

```text
┌────────────────────────────────────────────┐
│          Query Filter em Ação              │
├────────────────────────────────────────────┤
│                                            │
│ Seu código:                                │
│ _context.Clientes                          │
│   .Where(c => c.Email == email)            │
│   .FirstOrDefault()                        │
│                                            │
│ EF Core modifica para:                     │
│ SELECT TOP 1 *                             │
│ FROM Clientes                              │
│ WHERE Ativo = 1                ← Filter    │
│   AND Email = @email           ← Seu Where│
│                                            │
│ ✅ Ambas as cláusulas são aplicadas       │
└────────────────────────────────────────────┘
```

### Query Filter vs Soft Delete

| Aspecto | Sem QF | Com QF |
|---------|--------|--------|
| **Syntax** | Escrever `.Where(c => c.Ativo)` manualmente | Automático em todas as queries |
| **Erro Comum** | Esquecer Where e retornar deletados | Impossível esquecer |
| **Segurança** | Alta chance de bug | Garantido |
| **Performance** | Depende do desenvolvedor | Sempre otimizado |

---

## 🔍 Detalhes

### Sintaxe Básica

```csharp
// Passo 1: Importar
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Domain.Entities;

// Passo 2: Usar em OnModelCreating
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Aplicar query filter para Cliente
    modelBuilder.Entity<Cliente>()
        .HasQueryFilter(c => c.Ativo);

    // Aplicar query filter para Endereco
    modelBuilder.Entity<Endereco>()
        .HasQueryFilter(e => e.Ativo);
}
```

### Query Filter com Extensões

Para manter o código limpo, criamos uma classe de extensão:

```csharp
public static class QueryFilterExtensions
{
    /// <summary>
    /// Aplica query filter global de soft delete para a entidade
    /// Filtra automaticamente registros onde Ativo = false
    /// </summary>
    public static void ApplyQueryFilters(this ModelBuilder modelBuilder)
    {
        // Cliente: Filtrar inativos
        modelBuilder.Entity<Cliente>()
            .HasQueryFilter(c => c.Ativo);

        // Endereco: Filtrar inativos
        modelBuilder.Entity<Endereco>()
            .HasQueryFilter(e => e.Ativo);
    }
}
```

### Contornando o Query Filter (Quando Necessário)

```csharp
// ✅ ATIVO: Retorna apenas clientes ativos
var ativos = await _context.Clientes.ToListAsync();

// ❌ INATIVO: Retorna clientes AND inativos (explicitamente)
var todosCom Deletados = await _context.Clientes
    .IgnoreQueryFilters()  // Desativa o query filter
    .ToListAsync();

// ✅ COMBINADO: Filtrar inativos explicitamente
var deletados = await _context.Clientes
    .IgnoreQueryFilters()
    .Where(c => !c.Ativo)
    .ToListAsync();
```

### Para Quem Precisa de Auditoria

```csharp
// Exemplo avançado com tracking de quem deletou
var clienteDeletado = await _context.Clientes
    .IgnoreQueryFilters()
    .Where(c => !c.Ativo && c.ClienteId == id)
    .FirstOrDefaultAsync();

Console.WriteLine($"Cliente deletado: {clienteDeletado.Email}");
Console.WriteLine($"Última atualização: {clienteDeletado.DataUltimaAtualizacao}");
// Você pode adicionar campos como DeletedBy, DeletedDate futuramente
```

---

## 💡 Por que?

1. **Segurança**: Impede acesso a dados deletados por acidente
2. **Consistência**: Todos os dados deletados são invisíveis por padrão
3. **Performance**: Índice em `Ativo` acelera o filtro
4. **Auditoria**: Dados deletados ainda existem se necessário
5. **Compliance**: Muitos sistemas exigem manter histórico
6. **Confiabilidade**: Reduz bugs relacionados a dados fantasma

---

## ✅ Resultado Esperado

### Comportamento em Runtime

```csharp
// Dados no banco:
// | ClienteId | Email           | Ativo |
// |-----------|-----------------|-------|
// | ID-1      | joao@mail.com   | 1     | ✅ Ativo
// | ID-2      | maria@mail.com  | 0     | ❌ Inativo (deletado)
// | ID-3      | pedro@mail.com  | 1     | ✅ Ativo

// ✅ QUERY COM FILTER:
var clientes = await _context.Clientes.ToListAsync();
// Retorna: 2 registros (ID-1, ID-3)
// O ID-2 não aparece

// ✅ QUERY IGNORANDO FILTER:
var todosCom Deletados = await _context.Clientes
    .IgnoreQueryFilters()
    .ToListAsync();
// Retorna: 3 registros (ID-1, ID-2, ID-3)
// Todos aparecem
```

### Verificação de SQL Gerado

```sql
-- Seu código C#:
var clientes = await _context.Clientes.ToListAsync();

-- SQL gerado automaticamente:
SELECT [c].[ClienteId], [c].[Email], [c].[Cpf], [c].[Role], 
       [c].[DataCriacao], [c].[DataUltimaAtualizacao], [c].[Ativo]
FROM [Clientes] AS [c]
WHERE [c].[Ativo] = CAST(1 AS bit)  ← Query filter aplicado!
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `QueryFilterExtensions.cs` criado em `Infrastructure/Data/Extensions/`
- ✅ Classe com método estático `ApplyQueryFilters(this ModelBuilder)`
- ✅ Cliente tem `.HasQueryFilter(c => c.Ativo)` configurado
- ✅ Endereco tem `.HasQueryFilter(e => e.Ativo)` configurado
- ✅ Método é chamado em `DbContext.OnModelCreating()`
- ✅ Classe compila sem erros
- ✅ Query filters aparecem nos comentários XML

---

## 📄 Arquivo Completo

### QueryFilterExtensions.cs

```csharp
using System;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Domain.Entities;

namespace NexusEcommerce.Infrastructure.Data.Extensions
{
    /// <summary>
    /// Extensões para aplicar Query Filters globais no DbContext
    /// Query Filters são predicates que são automaticamente aplicados a todas as queries
    /// de uma entidade, permitindo implementar soft delete global
    /// </summary>
    public static class QueryFilterExtensions
    {
        /// <summary>
        /// Aplica Query Filters para implementar soft delete global
        /// Todas as queries retornarão apenas registros com Ativo = true
        /// </summary>
        /// <param name="modelBuilder">O model builder do DbContext</param>
        /// <remarks>
        /// Após aplicar este filter:
        /// - _context.Clientes.ToListAsync() retorna apenas clientes ativos
        /// - _context.Enderecos.ToListAsync() retorna apenas endereços ativos
        /// 
        /// Para contornar o filtro (quando necessário):
        /// - .IgnoreQueryFilters() desativa o filtro para aquela query
        /// 
        /// Exemplo:
        /// var todosCom Deletados = _context.Clientes
        ///     .IgnoreQueryFilters()
        ///     .ToListAsync();
        /// </remarks>
        public static void ApplyQueryFilters(this ModelBuilder modelBuilder)
        {
            if (modelBuilder == null)
                throw new ArgumentNullException(nameof(modelBuilder));

            // ========================================================================
            // CLIENTE - Query Filter para Soft Delete
            // ========================================================================
            /// <summary>
            /// Query filter para Cliente: filtra registros inativos
            /// Aplicado automaticamente a TODAS as queries em Clientes
            /// 
            /// Comportamento:
            /// - Quando você faz: _context.Clientes.ToListAsync()
            /// - EF Core automaticamente adiciona: WHERE Ativo = 1
            /// 
            /// SQL Resultante:
            /// SELECT ... FROM Clientes WHERE Ativo = 1
            /// </summary>
            modelBuilder.Entity<Cliente>()
                .HasQueryFilter(c => c.Ativo)
                .WithComment("Query filter ativo: retorna apenas clientes com Ativo = true");

            // ========================================================================
            // ENDERECO - Query Filter para Soft Delete
            // ========================================================================
            /// <summary>
            /// Query filter para Endereco: filtra registros inativos
            /// Aplicado automaticamente a TODAS as queries em Enderecos
            /// 
            /// Comportamento:
            /// - Quando você faz: _context.Enderecos.ToListAsync()
            /// - EF Core automaticamente adiciona: WHERE Ativo = 1
            /// 
            /// SQL Resultante:
            /// SELECT ... FROM Enderecos WHERE Ativo = 1
            /// </summary>
            modelBuilder.Entity<Endereco>()
                .HasQueryFilter(e => e.Ativo)
                .WithComment("Query filter ativo: retorna apenas endereços com Ativo = true");
        }
    }
}
```

### Uso no DbContext (Preview - Veja PASSO 11)

```csharp
// Em NexusDbContext.cs (será criado no PASSO 11)
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // ✅ Aplicar todas as query filters globalmente
    modelBuilder.ApplyQueryFilters();

    // ✅ Aplicar configurações de Entity Mapping
    modelBuilder.ApplyConfiguration(new ClienteConfiguration());
    modelBuilder.ApplyConfiguration(new EnderecoConfiguration());
}
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 11: DbContext Setup

No próximo passo, criaremos a classe `NexusDbContext` que herda de `DbContext` e integra todas as configurações dos passos anteriores (ClienteConfiguration, EnderecoConfiguration, QueryFilters).

**Arquivo a Criar**: `AULA_02_PASSO_11_DBCONTEXT_SETUP.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 10 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Criar DbContext que aplica esta extension.
