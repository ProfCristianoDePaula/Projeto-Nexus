# 🎯 PASSO 05: ENTIDADE CLIENTE BASE

## **🎯 Objetivo**

Criar a **Entidade Cliente** principal que representa um usuário no sistema, integrando os enums e value objects criados nos passos anteriores.

---

## **📂 Arquivos a Criar**

```text
src/
└── NexusEcommerce.Usuario.Domain/
    └── Entities/
        └── Cliente.cs  ✅ CRIAR
```

---

## **📚 Conceito: Entidade vs Value Object**

| **Aspecto** | **Entidade** | **Value Object** |
|------------|-------------|------------------|
| **Identidade** | Tem ID único | Sem identidade |
| **Ciclo de vida** | Longa existência | Efêmera |
| **Mutabilidade** | Pode mudar | Imutável |
| **Comparação** | Por ID | Por valor |
| **Exemplo** | Cliente (tem ID) | CPF (só valor importa) |

Cliente é uma **Entidade** porque tem ciclo de vida (criar, atualizar, deletar) e identidade (ClienteId).

---

## **🔍 Estrutura da Entidade Cliente**

| **Propriedade** | **Tipo** | **Descrição** |
|----------------|---------|--------------|
| **ClienteId** | Guid | ID único (chave primária) |
| **NomeCompleto** | string | Nome da pessoa |
| **Email** | Email (VO) | Email único normalizado |
| **Cpf** | Cpf (VO) | CPF validado |
| **Role** | Role (Enum) | Papel do cliente |
| **DataCriacao** | DateTime | Quando foi criado |
| **DataUltimaAtualizacao** | DateTime | Quando foi atualizado |
| **Ativo** | bool | Soft delete flag |

---

## **💡 Por que Estruturar Assim?**

1. **Segurança**: Email e CPF são validados automaticamente
2. **Auditoria**: Rastreamento de criação/atualização
3. **Soft Delete**: Não apaga, apenas marca como inativo
4. **DDD**: Segue princípios de Domain-Driven Design

---

## **✅ Resultado Esperado**

```csharp
// Criação
var cliente = new Cliente(
    nomeCompleto: "João Silva",
    email: Email.Criar("joao@example.com"),
    cpf: Cpf.Criar("123.456.789-09"),
    role: Role.Cliente
);

// Uso
Console.WriteLine(cliente.Email.Formatado);      // joao@example.com
Console.WriteLine(cliente.Cpf.Formatado);        // 123.456.789-09
Console.WriteLine(cliente.Role);                 // Cliente
Console.WriteLine(cliente.Ativo);                // true

// Desativar (soft delete)
cliente.Desativar();
Console.WriteLine(cliente.Ativo);                // false
```

---

## **📝 Verificação de Sucesso**

- ✅ Arquivo `Cliente.cs` criado em `Entities/`
- ✅ Construtor privado (padrão de agregado)
- ✅ Factory method `Criar()` público
- ✅ Método `Desativar()` para soft delete
- ✅ Propriedades de auditoria (DataCriacao, etc)
- ✅ Compilação sem erros

---

## **📄 Arquivo Completo: `Cliente.cs`**

```csharp
using NexusEcommerce.Usuario.Domain.Enums;
using NexusEcommerce.Usuario.Domain.ValueObjects;

namespace NexusEcommerce.Usuario.Domain.Entities;

/// <summary>
/// Entidade que representa um Cliente no sistema.
/// 
/// Um cliente é a raiz da agregação e possui:
/// - Identidade única (ClienteId)
/// - Dados pessoais (nome, email, CPF)
/// - Papéis e permissões (Role)
/// - Histórico de auditoria (datas de criação/atualização)
/// - Suporte a soft delete (Ativo flag)
/// - Relacionamento com múltiplos endereços
/// 
/// Padrão de Agregado de DDD:
/// - Construtor privado (não cria direto)
/// - Factory method Criar() para criação validada
/// - Value Objects para dados complexos (Email, CPF)
/// 
/// Ciclo de vida:
/// 1. Cliente.Criar() → Criado e ativo
/// 2. cliente.Atualizar() → Pode ser atualizado
/// 3. cliente.Desativar() → Soft delete (Ativo = false)
/// </summary>
public class Cliente
{
    /// <summary>
    /// Identificador único do cliente (chave primária).
    /// GUID garante unicidade mesmo em distribuição.
    /// </summary>
    public Guid ClienteId { get; private init; }

    /// <summary>
    /// Nome completo do cliente.
    /// </summary>
    public string NomeCompleto { get; private set; }

    /// <summary>
    /// Email do cliente (Value Object).
    /// Já contém validação e normalização.
    /// </summary>
    public Email Email { get; private set; }

    /// <summary>
    /// CPF do cliente (Value Object).
    /// Já contém validação segundo módulo 11.
    /// </summary>
    public Cpf Cpf { get; private set; }

    /// <summary>
    /// Role/Papel do cliente no sistema.
    /// Define suas permissões (Cliente, Gerente, Admin).
    /// </summary>
    public Role Role { get; private set; }

    /// <summary>
    /// Data e hora de criação do registro.
    /// Definida automaticamente na criação.
    /// </summary>
    public DateTime DataCriacao { get; private init; }

    /// <summary>
    /// Data e hora da última atualização do registro.
    /// Atualizada sempre que há mudança.
    /// </summary>
    public DateTime DataUltimaAtualizacao { get; private set; }

    /// <summary>
    /// Flag para Soft Delete.
    /// 
    /// Quando true: cliente ativo e visível
    /// Quando false: cliente deletado logicamente (inativo)
    /// 
    /// Nunca deleta fisicamente do banco, apenas marca como inativo.
    /// Essa abordagem preserva histórico e relacionamentos.
    /// </summary>
    public bool Ativo { get; private set; }

    /// <summary>
    /// Relacionamento: um cliente pode ter múltiplos endereços.
    /// Inicializado com lista vazia para evitar null reference.
    /// </summary>
    public virtual ICollection<Endereco> Enderecos { get; private init; } = new List<Endereco>();

    /// <summary>
    /// Construtor privado.
    /// 
    /// Use Cliente.Criar() para criar instâncias.
    /// O construtor privado garante que apenas a factory
    /// pode criar instâncias, centralizando validações.
    /// </summary>
    private Cliente(
        Guid clienteId,
        string nomeCompleto,
        Email email,
        Cpf cpf,
        Role role,
        DateTime dataCriacao)
    {
        ClienteId = clienteId;
        NomeCompleto = nomeCompleto;
        Email = email;
        Cpf = cpf;
        Role = role;
        DataCriacao = dataCriacao;
        DataUltimaAtualizacao = dataCriacao;
        Ativo = true;
    }

    /// <summary>
    /// Factory Method para criar um novo Cliente.
    /// 
    /// Centraliza toda a lógica de criação e validação.
    /// 
    /// Parâmetros:
    /// - nomeCompleto: Não pode estar vazio
    /// - email: Será validado automaticamente pelo Email.Criar()
    /// - cpf: Será validado automaticamente pelo Cpf.Criar()
    /// - role: Define as permissões iniciais
    /// 
    /// Retorna: Novo cliente criado e ativo
    /// 
    /// Lança exceção se algum parâmetro for inválido.
    /// </summary>
    public static Cliente Criar(
        string nomeCompleto,
        Email email,
        Cpf cpf,
        Role role = Role.Cliente)
    {
        // Validações básicas
        if (string.IsNullOrWhiteSpace(nomeCompleto))
            throw new ArgumentException("Nome completo é obrigatório", nameof(nomeCompleto));

        if (email == null)
            throw new ArgumentNullException(nameof(email), "Email é obrigatório");

        if (cpf == null)
            throw new ArgumentNullException(nameof(cpf), "CPF é obrigatório");

        // Cria instância
        return new Cliente(
            clienteId: Guid.NewGuid(),
            nomeCompleto: nomeCompleto.Trim(),
            email: email,
            cpf: cpf,
            role: role,
            dataCriacao: DateTime.UtcNow
        );
    }

    /// <summary>
    /// Atualiza os dados do cliente.
    /// 
    /// Pode atualizar:
    /// - Nome completo
    /// - Email (revalidado)
    /// - CPF (revalidado)
    /// - Role (apenas por admin)
    /// 
    /// Atualiza automaticamente DataUltimaAtualizacao.
    /// </summary>
    public void Atualizar(
        string nomeCompleto,
        Email email,
        Cpf cpf,
        Role role)
    {
        if (string.IsNullOrWhiteSpace(nomeCompleto))
            throw new ArgumentException("Nome completo é obrigatório", nameof(nomeCompleto));

        if (email == null)
            throw new ArgumentNullException(nameof(email));

        if (cpf == null)
            throw new ArgumentNullException(nameof(cpf));

        NomeCompleto = nomeCompleto.Trim();
        Email = email;
        Cpf = cpf;
        Role = role;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Desativa o cliente (Soft Delete).
    /// 
    /// Marca como inativo sem deletar do banco.
    /// Preserva histórico e relacionamentos.
    /// Queries futuras devem filtrar por Ativo = true.
    /// </summary>
    public void Desativar()
    {
        Ativo = false;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Reativa um cliente que foi desativado.
    /// </summary>
    public void Reativar()
    {
        Ativo = true;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Adiciona um novo endereço ao cliente.
    /// </summary>
    public void AdicionarEndereco(Endereco endereco)
    {
        if (endereco == null)
            throw new ArgumentNullException(nameof(endereco));

        if (!Enderecos.Any(e => e.EnderecoId == endereco.EnderecoId))
        {
            Enderecos.Add(endereco);
            DataUltimaAtualizacao = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Remove um endereço do cliente (soft delete).
    /// </summary>
    public void RemoverEndereco(Guid enderecoId)
    {
        var endereco = Enderecos.FirstOrDefault(e => e.EnderecoId == enderecoId);
        if (endereco != null)
        {
            endereco.Desativar();
            DataUltimaAtualizacao = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Obtem um endereço ativo pelo ID.
    /// </summary>
    public Endereco ObterEndereco(Guid enderecoId) => 
        Enderecos.FirstOrDefault(e => e.EnderecoId == enderecoId && e.Ativo);

    /// <summary>
    /// Obtem todos os endereços ativos.
    /// </summary>
    public IEnumerable<Endereco> ObterEnderecosAtivos() => 
        Enderecos.Where(e => e.Ativo);
}
```

---

## **🔗 Próximos Passos**

Após este passo, iremos para **PASSO 06: Entidade Endereco**, que criará o relacionamento 1:N.

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Data: 14/04/2026 | Status: ✅ PRONTO
