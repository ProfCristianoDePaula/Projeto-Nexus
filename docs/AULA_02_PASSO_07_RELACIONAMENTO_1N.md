# 🎯 PASSO 07: Relacionamento 1:N Entre Cliente e Endereço

## 🎯 Objetivo

Configurar o relacionamento **um-para-muitos (1:N)** entre as entidades `Cliente` e `Endereco`, permitindo que um cliente tenha múltiplos endereços. Este passo estabelece a **navegação bidirecional** essencial para o Entity Framework Core gerenciar a relação corretamente.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
└── Domain/
    ├── Entities/
    │   ├── Cliente.cs          ← Modificar (adicionar ICollection<Endereco>)
    │   └── Endereco.cs         ← Já existe do PASSO 06 (contém referência FK)
```

---

## 📚 Conceito

### O que é um Relacionamento 1:N?

Um relacionamento **um-para-muitos** significa:

- **Um Cliente** pode ter **Múltiplos Endereços**
- **Um Endereço** pertence a **Exatamente Um Cliente**
- Representado por: `Cliente (1) ← Fk → (N) Endereco`

### Componentes Necessários

```text
┌─────────────────────────┐
│     Cliente (Lado 1)    │
├─────────────────────────┤
│ Guid ClienteId (PK)     │
│ string Email            │
│ Cpf Cpf                 │
│ Role Role               │
│ ICollection<Endereco>   │ ← Coleção de endereços
│ DateTime DataCriacao    │
│ bool Ativo              │
└─────────────────────────┘
            ▲
            │ (1)
            │
            │ (N)
            │
┌─────────────────────────┐
│   Endereco (Lado N)     │
├─────────────────────────┤
│ Guid EnderecoId (PK)    │
│ Guid ClienteId (FK) ◄───┼── Foreign Key
│ TipoEndereco Tipo       │
│ string Rua              │
│ ...                     │
│ virtual Cliente         │ ← Referência inversa
└─────────────────────────┘
```

### Navegação Bidirecional

| Aspecto | Descrição |
|---------|-----------|
| **De Cliente** | `cliente.Enderecos` → lista de todos os endereços do cliente |
| **De Endereco** | `endereco.Cliente` → referência para o cliente proprietário |
| **Foreign Key** | `endereco.ClienteId` → chave estrangeira que liga a Endereco |
| **Type** | `ICollection<Endereco>` no lado 1, `virtual Cliente` no lado N |

---

## 🔍 Detalhes

### Propriedades Necessárias em Cliente

```csharp
// ✅ DEVE ESTAR em Cliente.cs
public ICollection<Endereco> Enderecos { get; private set; } = new HashSet<Endereco>();
```

### Propriedades Necessárias em Endereco

```csharp
// ✅ DEVE ESTAR em Endereco.cs
public Guid ClienteId { get; private set; }              // Foreign Key
public virtual Cliente Cliente { get; private set; }    // Navegação
```

### Comportamentos Esperados

| Comportamento | Descrição | Código |
|---------------|-----------|--------|
| **Adicionar** | Adiciona novo endereço à coleção | `cliente.Enderecos.Add(endereco)` |
| **Remover** | Remove endereço da coleção | `cliente.Enderecos.Remove(endereco)` |
| **Listar** | Acessa todos os endereços | `cliente.Enderecos.ToList()` |
| **Lazy Loading** | Carrega automaticamente via `virtual` | `endereco.Cliente` (quando configurado) |

### Cascata de Deleção

Quando um **Cliente é deletado (soft delete via `Ativo = false`)**:

- Todos os seus **Endereços também devem ser desativados**
- Implementado via EF Core Cascade Delete (PASSO 09)
- Não é deleção física, é soft delete para todos

---

## 💡 Por que?

1. **Integridade Referencial**: Garante que não existem endereços órfãos
2. **Navegação Eficiente**: Permite acessar endereços de um cliente rapidamente
3. **Lazy Loading**: Carrega dados relacionados conforme necessário
4. **Manutenção**: Mudanças no cliente refletem automaticamente nos endereços
5. **Queries Flexíveis**: LINQ pode navegar a relação em ambas as direções

---

## ✅ Resultado Esperado

### Comportamento em Runtime

```csharp
// Criar um cliente
var cliente = Cliente.Criar(
    email: Email.Criar("joao@exemplo.com"),
    cpf: Cpf.Criar("12345678900"),
    role: Role.Cliente
);

// Criar um endereço
var endereco = Endereco.Criar(
    clienteId: cliente.ClienteId,
    tipo: TipoEndereco.Residencial,
    rua: "Rua Principal",
    numero: "123",
    bairro: "Centro",
    cidade: "São Paulo",
    estado: "SP",
    cep: "01310100"
);

// Adicionar endereço ao cliente
cliente.Enderecos.Add(endereco);

// ✅ Agora podemos acessar:
Console.WriteLine(cliente.Enderecos.Count);           // Output: 1
Console.WriteLine(endereco.Cliente.Email.Valor);     // Output: joao@exemplo.com
```

### Verificação de Navegação

```csharp
// De Cliente para Endereços
foreach (var addr in cliente.Enderecos)
{
    Console.WriteLine($"Endereço: {addr.Rua}, {addr.Numero}");
}

// De Endereço para Cliente
var proprietario = endereco.Cliente;
Console.WriteLine($"Proprietário: {proprietario.Email.Valor}");
```

---

## 📝 Verificação de Sucesso

- ✅ Cliente contém `ICollection<Endereco> Enderecos` com inicialização
- ✅ Endereco contém `Guid ClienteId` (chave estrangeira)
- ✅ Endereco contém `virtual Cliente` (navegação inversa)
- ✅ Coleção de Enderecos inicializa como `new HashSet<Endereco>()`
- ✅ Ambas as classes compilam sem erros
- ✅ Relacionamento é configurável via Entity Framework (próximos passos)

---

## 📄 Arquivo Completo

### Cliente.cs (Após Modificação - PASSO 05 + Relacionamento)

```csharp
using System;
using System.Collections.Generic;
using NexusEcommerce.Domain.ValueObjects;

namespace NexusEcommerce.Domain.Entities
{
    /// <summary>
    /// Entidade agregada Cliente - Raiz de agregado do domínio
    /// Representa um cliente do sistema com dados pessoais e autorização
    /// </summary>
    public class Cliente
    {
        /// <summary>
        /// Identificador único do cliente (chave primária)
        /// </summary>
        public Guid ClienteId { get; private init; }

        /// <summary>
        /// Email do cliente como Value Object (imutável, validado)
        /// </summary>
        public Email Email { get; private set; }

        /// <summary>
        /// CPF do cliente como Value Object (imutável, validado com módulo 11)
        /// </summary>
        public Cpf Cpf { get; private set; }

        /// <summary>
        /// Papel/Permissão do usuário no sistema
        /// </summary>
        public Role Role { get; private set; }

        /// <summary>
        /// Coleção de endereços associados ao cliente
        /// Relacionamento 1:N - Um cliente pode ter múltiplos endereços
        /// </summary>
        public ICollection<Endereco> Enderecos { get; private set; } = new HashSet<Endereco>();

        /// <summary>
        /// Data de criação do registro
        /// </summary>
        public DateTime DataCriacao { get; private init; }

        /// <summary>
        /// Data da última atualização
        /// </summary>
        public DateTime DataUltimaAtualizacao { get; private set; }

        /// <summary>
        /// Indica se o cliente está ativo (soft delete)
        /// </summary>
        public bool Ativo { get; private set; }

        /// <summary>
        /// Construtor privado para encapsular a criação
        /// </summary>
        private Cliente(
            Guid clienteId,
            Email email,
            Cpf cpf,
            Role role,
            DateTime dataCriacao,
            bool ativo = true)
        {
            ClienteId = clienteId;
            Email = email ?? throw new ArgumentNullException(nameof(email));
            Cpf = cpf ?? throw new ArgumentNullException(nameof(cpf));
            Role = role;
            DataCriacao = dataCriacao;
            DataUltimaAtualizacao = dataCriacao;
            Ativo = ativo;
        }

        /// <summary>
        /// Factory method para criar um novo cliente com validações
        /// </summary>
        public static Cliente Criar(Email email, Cpf cpf, Role role = Role.Cliente)
        {
            if (email == null)
                throw new ArgumentNullException(nameof(email), "Email é obrigatório");
            if (cpf == null)
                throw new ArgumentNullException(nameof(cpf), "CPF é obrigatório");

            var cliente = new Cliente(
                clienteId: Guid.NewGuid(),
                email: email,
                cpf: cpf,
                role: role,
                dataCriacao: DateTime.UtcNow
            );

            return cliente;
        }

        /// <summary>
        /// Atualiza email e papel do cliente
        /// </summary>
        public void Atualizar(Email novoEmail, Role novoRole)
        {
            if (novoEmail != null)
                Email = novoEmail;

            Role = novoRole;
            DataUltimaAtualizacao = DateTime.UtcNow;
        }

        /// <summary>
        /// Desativa o cliente (soft delete)
        /// </summary>
        public void Desativar()
        {
            if (!Ativo)
                throw new InvalidOperationException("Cliente já foi desativado");

            Ativo = false;
            DataUltimaAtualizacao = DateTime.UtcNow;
        }

        /// <summary>
        /// Reativa um cliente desativado
        /// </summary>
        public void Reativar()
        {
            if (Ativo)
                throw new InvalidOperationException("Cliente já está ativo");

            Ativo = true;
            DataUltimaAtualizacao = DateTime.UtcNow;
        }

        /// <summary>
        /// Adiciona um novo endereço ao cliente
        /// </summary>
        public void AdicionarEndereco(Endereco endereco)
        {
            if (endereco == null)
                throw new ArgumentNullException(nameof(endereco));
            if (endereco.ClienteId != ClienteId)
                throw new InvalidOperationException("Endereço não pertence a este cliente");

            Enderecos.Add(endereco);
        }

        /// <summary>
        /// Remove um endereço do cliente
        /// </summary>
        public void RemoverEndereco(Endereco endereco)
        {
            if (endereco == null)
                throw new ArgumentNullException(nameof(endereco));

            Enderecos.Remove(endereco);
        }

        /// <summary>
        /// Retorna a quantidade de endereços ativos
        /// </summary>
        public int QuantidadeEnderecosAtivos()
        {
            return Enderecos.Count(e => e.Ativo);
        }

        /// <summary>
        /// Obtém o primeiro endereço do tipo especificado
        /// </summary>
        public Endereco ObterEnderecoPorTipo(TipoEndereco tipo)
        {
            return Enderecos.FirstOrDefault(e => e.Tipo == tipo && e.Ativo);
        }
    }
}
```

### Endereco.cs (Propriedades Mínimas do PASSO 06 - Confirmação)

```csharp
// Propriedades ESSENCIAIS para o relacionamento 1:N:

namespace NexusEcommerce.Domain.Entities
{
    public class Endereco
    {
        // ... outras propriedades ...

        /// <summary>
        /// Chave estrangeira para Cliente (Foreign Key)
        /// Garante a relação 1:N com Cliente
        /// </summary>
        public Guid ClienteId { get; private set; }

        /// <summary>
        /// Navegação inversa para o Cliente proprietário
        /// Virtual permite Lazy Loading via Entity Framework
        /// </summary>
        public virtual Cliente Cliente { get; private set; }

        // ... resto do código ...
    }
}
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 08: EF Configuration Cliente

No próximo passo, configuraremos como o Entity Framework Core deve mapear o relacionamento 1:N usando **Fluent API**, especificando:

- Chave primária
- Chave estrangeira
- Comportamento de cascata
- Índices para performance

**Arquivo a Criar**: `AULA_02_PASSO_08_EF_CONFIGURATION_CLIENTE.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 07 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Implementar o relacionamento no código e avançar para PASSO 08.
