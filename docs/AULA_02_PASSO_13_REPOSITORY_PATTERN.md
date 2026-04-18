# 🎯 PASSO 13: Repository Pattern - Camada de Acesso a Dados

## 🎯 Objetivo

Implementar o **Repository Pattern** criando interfaces e classes que encapsulam todas as operações de dados. Isso separa a **lógica de negócio** (Application Layer) do **acesso a dados** (Infrastructure Layer), tornando o código mais testável e manutenível.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
├── Domain/
│   └── Interfaces/
│       └── Repositories/
│           ├── IClienteRepository.cs      ← CRIAR (interface)
│           └── IEnderecoRepository.cs     ← CRIAR (interface)
│
└── Infrastructure/
    └── Data/
        └── Repositories/
            ├── ClienteRepository.cs       ← CRIAR (implementação)
            └── EnderecoRepository.cs      ← CRIAR (implementação)
```

---

## 📚 Conceito

### O que é Repository Pattern?

O **Repository Pattern** encapsula a lógica de acesso a dados atrás de uma **interface**, permitindo:

```text
Application Layer
       ↓
   IClienteRepository (Interface)
       ↓
   ClienteRepository (Implementação)
       ↓
   NexusDbContext (DbContext)
       ↓
SQL Server Database
```

### Vantagens

```text
┌─────────────────────────────────────────┐
│      Sem Repository Pattern             │
├─────────────────────────────────────────┤
│ Service:                                │
│  public async Task CreateAsync(...)     │
│  {                                      │
│    _context.Clientes.Add(cliente);      │
│    _context.SaveChangesAsync();         │
│  }                                      │
│                                         │
│  Lógica de DB espalhada na App          │
│  Difícil testar                         │
│  Mudança em DB afeta toda app           │
└─────────────────────────────────────────┘

┌─────────────────────────────────────────┐
│      Com Repository Pattern             │
├─────────────────────────────────────────┤
│ Service:                                │
│  public async Task CreateAsync(...)     │
│  {                                      │
│    await _repository.Add(cliente);      │
│  }                                      │
│                                         │
│ Repository:                             │
│  public async Task Add(Cliente c)       │
│  {                                      │
│    _context.Clientes.Add(c);            │
│    await _context.SaveChangesAsync();   │
│  }                                      │
│                                         │
│  DB encapsulado em uma camada           │
│  Fácil testar (mock repository)         │
│  Mudança em DB afeta apenas repo        │
└─────────────────────────────────────────┘
```

### Operações Básicas de Repository

| Operação | Método | Descrição |
|----------|--------|-----------|
| **Ler** | GetByIdAsync(id) | Buscar um registro |
| **Ler** | GetAllAsync() | Listar todos |
| **Criar** | AddAsync(entity) | Inserir novo |
| **Atualizar** | UpdateAsync(entity) | Modificar |
| **Deletar** | DeleteAsync(id) | Deletar (soft delete) |
| **Buscar** | FindAsync(predicate) | Buscar com condição |

---

## 🔍 Detalhes

### Interface IClienteRepository

```csharp
public interface IClienteRepository
{
    // Ler
    Task<Cliente> GetByIdAsync(Guid id);
    Task<Cliente> GetByEmailAsync(string email);
    Task<IEnumerable<Cliente>> GetAllAsync();

    // Criar
    Task AddAsync(Cliente cliente);

    // Atualizar
    Task UpdateAsync(Cliente cliente);

    // Deletar (soft delete)
    Task DeleteAsync(Guid id);

    // Existência
    Task<bool> ExistsAsync(Guid id);
    Task<bool> ExistsByEmailAsync(string email);
}
```

### Implementação ClienteRepository

```csharp
public class ClienteRepository : IClienteRepository
{
    private readonly NexusDbContext _context;

    public ClienteRepository(NexusDbContext context)
    {
        _context = context;
    }

    public async Task<Cliente> GetByIdAsync(Guid id)
    {
        return await _context.Clientes
            .FirstOrDefaultAsync(c => c.ClienteId == id);
    }

    public async Task<Cliente> GetByEmailAsync(string email)
    {
        return await _context.Clientes
            .FirstOrDefaultAsync(c => c.Email.Valor == email);
    }

    public async Task<IEnumerable<Cliente>> GetAllAsync()
    {
        return await _context.Clientes.ToListAsync();
    }

    public async Task AddAsync(Cliente cliente)
    {
        await _context.Clientes.AddAsync(cliente);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Cliente cliente)
    {
        _context.Clientes.Update(cliente);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente != null)
        {
            cliente.Desativar();  // Soft delete
            _context.Clientes.Update(cliente);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _context.Clientes
            .AnyAsync(c => c.ClienteId == id);
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await _context.Clientes
            .AnyAsync(c => c.Email.Valor == email);
    }
}
```

---

## 💡 Por que?

1. **Separação de Responsabilidades**: Service foca em lógica, Repository foca em dados
2. **Testabilidade**: Fácil fazer mock de IClienteRepository para testes
3. **Manutenibilidade**: Mudanças em acesso a dados ficam isoladas
4. **Reutilização**: Repository pode ser usado por múltiplos serviços
5. **Abstração**: Application não precisa saber sobre DbContext

---

## ✅ Resultado Esperado

### Uso em Serviço

```csharp
public class ClienteService
{
    private readonly IClienteRepository _repository;

    public ClienteService(IClienteRepository repository)
    {
        _repository = repository;
    }

    public async Task<ClienteResponse> CreateAsync(RegistrarClienteRequest request)
    {
        // Validar
        if (await _repository.ExistsByEmailAsync(request.Email))
            throw new InvalidOperationException("Email já registrado");

        // Criar
        var cliente = Cliente.Criar(
            email: Email.Criar(request.Email),
            cpf: Cpf.Criar(request.Cpf)
        );

        // Persistir
        await _repository.AddAsync(cliente);

        return MapToResponse(cliente);
    }

    public async Task<ClienteResponse> GetByIdAsync(Guid id)
    {
        var cliente = await _repository.GetByIdAsync(id);
        if (cliente == null)
            throw new KeyNotFoundException($"Cliente {id} não encontrado");

        return MapToResponse(cliente);
    }
}
```

### Injeção de Dependência

```csharp
// Em Program.cs
builder.Services
    .AddScoped<IClienteRepository, ClienteRepository>()
    .AddScoped<IEnderecoRepository, EnderecoRepository>()
    .AddScoped<ClienteService>()
    .AddScoped<EnderecoService>();
```

---

## 📝 Verificação de Sucesso

- ✅ Interface `IClienteRepository` criada em `Domain/Interfaces/Repositories/`
- ✅ Interface `IEnderecoRepository` criada em `Domain/Interfaces/Repositories/`
- ✅ Implementação `ClienteRepository` criada em `Infrastructure/Data/Repositories/`
- ✅ Implementação `EnderecoRepository` criada em `Infrastructure/Data/Repositories/`
- ✅ Métodos básicos: GetByIdAsync, GetAllAsync, AddAsync, UpdateAsync, DeleteAsync
- ✅ Métodos de busca: GetByEmailAsync (Cliente), FindByClienteIdAsync (Endereco)
- ✅ Métodos de existência: ExistsAsync, ExistsByEmailAsync
- ✅ Repositories usam DbContext corretamente
- ✅ Todas as classes compilam sem erros
- ✅ Podem ser registradas em DI

---

## 📄 Arquivos Completos

### 1. IClienteRepository.cs (Interface)

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NexusEcommerce.Domain.Entities;

namespace NexusEcommerce.Domain.Interfaces.Repositories
{
    /// <summary>
    /// Interface para o repositório de Cliente
    /// Define o contrato para operações de dados com entidade Cliente
    /// Implementação: ClienteRepository em Infrastructure.Data.Repositories
    /// </summary>
    public interface IClienteRepository
    {
        // ====================================================================
        // OPERAÇÕES DE LEITURA
        // ====================================================================

        /// <summary>
        /// Busca um cliente por ID
        /// </summary>
        /// <param name="id">ID do cliente (GUID)</param>
        /// <returns>Cliente se encontrado, null caso contrário</returns>
        Task<Cliente> GetByIdAsync(Guid id);

        /// <summary>
        /// Busca um cliente por email
        /// </summary>
        /// <param name="email">Email do cliente</param>
        /// <returns>Cliente se encontrado, null caso contrário</returns>
        Task<Cliente> GetByEmailAsync(string email);

        /// <summary>
        /// Obtém todos os clientes ativos
        /// </summary>
        /// <returns>Coleção de clientes (query filter aplicado automaticamente)</returns>
        Task<IEnumerable<Cliente>> GetAllAsync();

        /// <summary>
        /// Busca clientes por papel/role
        /// </summary>
        /// <param name="role">Role do usuário</param>
        /// <returns>Coleção de clientes com esse papel</returns>
        Task<IEnumerable<Cliente>> GetByRoleAsync(Role role);

        // ====================================================================
        // OPERAÇÕES DE CRIAÇÃO
        // ====================================================================

        /// <summary>
        /// Adiciona um novo cliente ao banco de dados
        /// </summary>
        /// <param name="cliente">Cliente a ser adicionado</param>
        /// <returns>Tarefa completada quando cliente é persistido</returns>
        Task AddAsync(Cliente cliente);

        // ====================================================================
        // OPERAÇÕES DE ATUALIZAÇÃO
        // ====================================================================

        /// <summary>
        /// Atualiza um cliente existente
        /// </summary>
        /// <param name="cliente">Cliente com dados atualizados</param>
        /// <returns>Tarefa completada quando atualização é persistida</returns>
        Task UpdateAsync(Cliente cliente);

        // ====================================================================
        // OPERAÇÕES DE DELEÇÃO (Soft Delete)
        // ====================================================================

        /// <summary>
        /// Deleta logicamente um cliente (soft delete, Ativo = false)
        /// </summary>
        /// <param name="id">ID do cliente a deletar</param>
        /// <returns>Tarefa completada quando deleção é persistida</returns>
        Task DeleteAsync(Guid id);

        // ====================================================================
        // OPERAÇÕES DE VERIFICAÇÃO
        // ====================================================================

        /// <summary>
        /// Verifica se um cliente existe
        /// </summary>
        /// <param name="id">ID do cliente</param>
        /// <returns>true se existe, false caso contrário</returns>
        Task<bool> ExistsAsync(Guid id);

        /// <summary>
        /// Verifica se um email já está registrado
        /// </summary>
        /// <param name="email">Email a verificar</param>
        /// <returns>true se email já existe, false caso contrário</returns>
        Task<bool> ExistsByEmailAsync(string email);

        /// <summary>
        /// Verifica se um CPF já está registrado
        /// </summary>
        /// <param name="cpf">CPF a verificar</param>
        /// <returns>true se CPF já existe, false caso contrário</returns>
        Task<bool> ExistsByCpfAsync(string cpf);

        // ====================================================================
        // CONTAGEM E ESTATÍSTICAS
        // ====================================================================

        /// <summary>
        /// Obtém o número total de clientes ativos
        /// </summary>
        /// <returns>Quantidade de clientes</returns>
        Task<int> CountAsync();
    }
}
```

### 2. IEnderecoRepository.cs (Interface)

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NexusEcommerce.Domain.Entities;

namespace NexusEcommerce.Domain.Interfaces.Repositories
{
    /// <summary>
    /// Interface para o repositório de Endereco
    /// Define o contrato para operações de dados com entidade Endereco
    /// Implementação: EnderecoRepository em Infrastructure.Data.Repositories
    /// </summary>
    public interface IEnderecoRepository
    {
        // ====================================================================
        // OPERAÇÕES DE LEITURA
        // ====================================================================

        /// <summary>
        /// Busca um endereço por ID
        /// </summary>
        /// <param name="id">ID do endereço</param>
        /// <returns>Endereco se encontrado, null caso contrário</returns>
        Task<Endereco> GetByIdAsync(Guid id);

        /// <summary>
        /// Obtém todos os endereços de um cliente
        /// </summary>
        /// <param name="clienteId">ID do cliente</param>
        /// <returns>Coleção de endereços do cliente</returns>
        Task<IEnumerable<Endereco>> GetByClienteIdAsync(Guid clienteId);

        /// <summary>
        /// Busca um endereço específico de um cliente por tipo
        /// </summary>
        /// <param name="clienteId">ID do cliente</param>
        /// <param name="tipo">Tipo do endereço (Residencial, Comercial, etc)</param>
        /// <returns>Endereco se encontrado, null caso contrário</returns>
        Task<Endereco> GetByClienteIdAndTipoAsync(Guid clienteId, TipoEndereco tipo);

        /// <summary>
        /// Busca endereços por CEP
        /// </summary>
        /// <param name="cep">CEP a buscar</param>
        /// <returns>Coleção de endereços com esse CEP</returns>
        Task<IEnumerable<Endereco>> GetByCepAsync(string cep);

        /// <summary>
        /// Busca endereços por cidade
        /// </summary>
        /// <param name="cidade">Nome da cidade</param>
        /// <returns>Coleção de endereços nessa cidade</returns>
        Task<IEnumerable<Endereco>> GetByCidadeAsync(string cidade);

        /// <summary>
        /// Obtém todos os endereços (com query filter de Ativo aplicado)
        /// </summary>
        /// <returns>Coleção de todos os endereços</returns>
        Task<IEnumerable<Endereco>> GetAllAsync();

        // ====================================================================
        // OPERAÇÕES DE CRIAÇÃO
        // ====================================================================

        /// <summary>
        /// Adiciona um novo endereço ao banco de dados
        /// </summary>
        /// <param name="endereco">Endereco a ser adicionado</param>
        /// <returns>Tarefa completada quando endereço é persistido</returns>
        Task AddAsync(Endereco endereco);

        /// <summary>
        /// Adiciona múltiplos endereços em uma única operação
        /// </summary>
        /// <param name="enderecos">Coleção de endereços a adicionar</param>
        /// <returns>Tarefa completada quando todos os endereços são persistidos</returns>
        Task AddRangeAsync(IEnumerable<Endereco> enderecos);

        // ====================================================================
        // OPERAÇÕES DE ATUALIZAÇÃO
        // ====================================================================

        /// <summary>
        /// Atualiza um endereço existente
        /// </summary>
        /// <param name="endereco">Endereco com dados atualizados</param>
        /// <returns>Tarefa completada quando atualização é persistida</returns>
        Task UpdateAsync(Endereco endereco);

        // ====================================================================
        // OPERAÇÕES DE DELEÇÃO (Soft Delete)
        // ====================================================================

        /// <summary>
        /// Deleta logicamente um endereço (soft delete)
        /// </summary>
        /// <param name="id">ID do endereço a deletar</param>
        /// <returns>Tarefa completada quando deleção é persistida</returns>
        Task DeleteAsync(Guid id);

        // ====================================================================
        // OPERAÇÕES DE VERIFICAÇÃO
        // ====================================================================

        /// <summary>
        /// Verifica se um endereço existe
        /// </summary>
        /// <param name="id">ID do endereço</param>
        /// <returns>true se existe, false caso contrário</returns>
        Task<bool> ExistsAsync(Guid id);

        /// <summary>
        /// Conta quantos endereços um cliente tem
        /// </summary>
        /// <param name="clienteId">ID do cliente</param>
        /// <returns>Número de endereços do cliente</returns>
        Task<int> CountByClienteIdAsync(Guid clienteId);
    }
}
```

### 3. ClienteRepository.cs (Implementação)

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Domain.Entities;
using NexusEcommerce.Domain.Interfaces.Repositories;
using NexusEcommerce.Infrastructure.Data;

namespace NexusEcommerce.Infrastructure.Data.Repositories
{
    /// <summary>
    /// Implementação do repositório para Cliente
    /// Encapsula todas as operações de dados com a entidade Cliente
    /// </summary>
    public class ClienteRepository : IClienteRepository
    {
        private readonly NexusDbContext _context;

        /// <summary>
        /// Construtor com injeção de NexusDbContext
        /// </summary>
        public ClienteRepository(NexusDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // ====================================================================
        // OPERAÇÕES DE LEITURA
        // ====================================================================

        /// <inheritdoc/>
        public async Task<Cliente> GetByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("ID não pode ser vazio", nameof(id));

            return await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ClienteId == id);
        }

        /// <inheritdoc/>
        public async Task<Cliente> GetByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email não pode ser vazio", nameof(email));

            return await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Email.Valor == email);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Cliente>> GetAllAsync()
        {
            return await _context.Clientes
                .AsNoTracking()
                .OrderBy(c => c.Email.Valor)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Cliente>> GetByRoleAsync(Role role)
        {
            return await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Role == role)
                .OrderBy(c => c.Email.Valor)
                .ToListAsync();
        }

        // ====================================================================
        // OPERAÇÕES DE CRIAÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task AddAsync(Cliente cliente)
        {
            if (cliente == null)
                throw new ArgumentNullException(nameof(cliente));

            await _context.Clientes.AddAsync(cliente);
            await _context.SaveChangesAsync();
        }

        // ====================================================================
        // OPERAÇÕES DE ATUALIZAÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task UpdateAsync(Cliente cliente)
        {
            if (cliente == null)
                throw new ArgumentNullException(nameof(cliente));

            _context.Clientes.Update(cliente);
            await _context.SaveChangesAsync();
        }

        // ====================================================================
        // OPERAÇÕES DE DELEÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task DeleteAsync(Guid id)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("ID não pode ser vazio", nameof(id));

            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente != null)
            {
                cliente.Desativar();  // Soft delete via método de domínio
                _context.Clientes.Update(cliente);
                await _context.SaveChangesAsync();
            }
        }

        // ====================================================================
        // OPERAÇÕES DE VERIFICAÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task<bool> ExistsAsync(Guid id)
        {
            if (id == Guid.Empty)
                return false;

            return await _context.Clientes
                .AnyAsync(c => c.ClienteId == id);
        }

        /// <inheritdoc/>
        public async Task<bool> ExistsByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            return await _context.Clientes
                .AnyAsync(c => c.Email.Valor == email);
        }

        /// <inheritdoc/>
        public async Task<bool> ExistsByCpfAsync(string cpf)
        {
            if (string.IsNullOrWhiteSpace(cpf))
                return false;

            return await _context.Clientes
                .AnyAsync(c => c.Cpf.Numero == cpf);
        }

        // ====================================================================
        // CONTAGEM
        // ====================================================================

        /// <inheritdoc/>
        public async Task<int> CountAsync()
        {
            return await _context.Clientes.CountAsync();
        }
    }
}
```

### 4. EnderecoRepository.cs (Implementação)

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NexusEcommerce.Domain.Entities;
using NexusEcommerce.Domain.Interfaces.Repositories;
using NexusEcommerce.Infrastructure.Data;

namespace NexusEcommerce.Infrastructure.Data.Repositories
{
    /// <summary>
    /// Implementação do repositório para Endereco
    /// Encapsula todas as operações de dados com a entidade Endereco
    /// </summary>
    public class EnderecoRepository : IEnderecoRepository
    {
        private readonly NexusDbContext _context;

        /// <summary>
        /// Construtor com injeção de NexusDbContext
        /// </summary>
        public EnderecoRepository(NexusDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // ====================================================================
        // OPERAÇÕES DE LEITURA
        // ====================================================================

        /// <inheritdoc/>
        public async Task<Endereco> GetByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("ID não pode ser vazio", nameof(id));

            return await _context.Enderecos
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EnderecoId == id);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Endereco>> GetByClienteIdAsync(Guid clienteId)
        {
            if (clienteId == Guid.Empty)
                throw new ArgumentException("ClienteId não pode ser vazio", nameof(clienteId));

            return await _context.Enderecos
                .AsNoTracking()
                .Where(e => e.ClienteId == clienteId)
                .OrderBy(e => e.Tipo)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<Endereco> GetByClienteIdAndTipoAsync(Guid clienteId, TipoEndereco tipo)
        {
            if (clienteId == Guid.Empty)
                throw new ArgumentException("ClienteId não pode ser vazio", nameof(clienteId));

            return await _context.Enderecos
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.ClienteId == clienteId && e.Tipo == tipo);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Endereco>> GetByCepAsync(string cep)
        {
            if (string.IsNullOrWhiteSpace(cep))
                throw new ArgumentException("CEP não pode ser vazio", nameof(cep));

            return await _context.Enderecos
                .AsNoTracking()
                .Where(e => e.Cep == cep)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Endereco>> GetByCidadeAsync(string cidade)
        {
            if (string.IsNullOrWhiteSpace(cidade))
                throw new ArgumentException("Cidade não pode ser vazia", nameof(cidade));

            return await _context.Enderecos
                .AsNoTracking()
                .Where(e => e.Cidade.Contains(cidade))
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Endereco>> GetAllAsync()
        {
            return await _context.Enderecos
                .AsNoTracking()
                .OrderBy(e => e.Cidade)
                .ToListAsync();
        }

        // ====================================================================
        // OPERAÇÕES DE CRIAÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task AddAsync(Endereco endereco)
        {
            if (endereco == null)
                throw new ArgumentNullException(nameof(endereco));

            await _context.Enderecos.AddAsync(endereco);
            await _context.SaveChangesAsync();
        }

        /// <inheritdoc/>
        public async Task AddRangeAsync(IEnumerable<Endereco> enderecos)
        {
            if (enderecos == null)
                throw new ArgumentNullException(nameof(enderecos));

            await _context.Enderecos.AddRangeAsync(enderecos);
            await _context.SaveChangesAsync();
        }

        // ====================================================================
        // OPERAÇÕES DE ATUALIZAÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task UpdateAsync(Endereco endereco)
        {
            if (endereco == null)
                throw new ArgumentNullException(nameof(endereco));

            _context.Enderecos.Update(endereco);
            await _context.SaveChangesAsync();
        }

        // ====================================================================
        // OPERAÇÕES DE DELEÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task DeleteAsync(Guid id)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("ID não pode ser vazio", nameof(id));

            var endereco = await _context.Enderecos.FindAsync(id);
            if (endereco != null)
            {
                endereco.Desativar();  // Soft delete via método de domínio
                _context.Enderecos.Update(endereco);
                await _context.SaveChangesAsync();
            }
        }

        // ====================================================================
        // OPERAÇÕES DE VERIFICAÇÃO
        // ====================================================================

        /// <inheritdoc/>
        public async Task<bool> ExistsAsync(Guid id)
        {
            if (id == Guid.Empty)
                return false;

            return await _context.Enderecos
                .AnyAsync(e => e.EnderecoId == id);
        }

        /// <inheritdoc/>
        public async Task<int> CountByClienteIdAsync(Guid clienteId)
        {
            if (clienteId == Guid.Empty)
                return 0;

            return await _context.Enderecos
                .CountAsync(e => e.ClienteId == clienteId);
        }
    }
}
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 14-17: Data Transfer Objects (DTOs)

Após o Repository Pattern, criaremos as classes de transferência de dados (DTOs) para comunicação entre API e clientes. As DTOs serão usadas nos endpoints para aceitar entrada e retornar respostas.

**Próximos Arquivos**: `AULA_02_PASSO_14_DTO_CLIENTE_RESPONSE.md`, e outros DTOs

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 13 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Criar DTOs para transferência de dados.

**RESUMO DO BLOCO 2 - COMPLETO ✅**

Você completou com sucesso os **PASSOS 07-13** (Configurações de Endereços):

- ✅ PASSO 07: Relacionamento 1:N entre Cliente e Endereco
- ✅ PASSO 08: EF Configuration Cliente (Fluent API)
- ✅ PASSO 09: EF Configuration Endereco (Fluent API + índices)
- ✅ PASSO 10: Query Filters (Soft Delete Global)
- ✅ PASSO 11: DbContext Setup (Integração)
- ✅ PASSO 12: Connection String e DI
- ✅ PASSO 13: Repository Pattern

**Próximo**: Você pode agora criar os PASSOS 14-17 (DTOs) ou continuar para qualquer outro bloco desejado.
