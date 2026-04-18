# 🎯 AULA 01 - PASSO 02: Camada Domain - Exceções e Value Objects

## 👨‍🏫 Contexto do Instrutor

> *"Vamos começar pelo coração do sistema. A camada Domain não conhece banco de dados, não conhece ASP.NET, não conhece nada do mundo externo. É C# puro. Aqui vivem as regras de negócio absolutas."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Implementar a **fundação da camada Domain** com:

✅ Exceção de Domínio (para tratamento de erros de negócio)<br />
✅ Value Objects imutáveis (CPF com validação)<br />
✅ Entidade Cliente com estado protegido (`private set`)<br />
✅ Encapsulamento rico (lógica dentro da entidade)<br />
✅ Zero dependências externas (testável sem mocks complexos)<br />

Ao final deste passo, você terá:

✅ Arquivo `DomainException.cs` - Exception base do sistema<br />
✅ Arquivo `Cpf.cs` - Value Object com validação oficial<br />
✅ Arquivo `Cliente.cs` - Entity com estado imutável<br />
✅ Testes unitários para cada componente<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ Domain-Driven Design (DDD)

```text
┌──────────────────────────────────────────────┐
│          UBIQUITOUS LANGUAGE                 │
│     (Linguagem do negócio compartilhada)     │
│                                              │
│  Cliente = Pessoa física cadastrada          │
│  CPF = Identificador único imutável          │
│  Value Object = Não tem ID, é imutável       │
└──────────────────────────────────────────────┘

DDD separa o código em 3 camadas conceituais:

1️⃣ CAMADA DE DOMÍNIO (Modelos ricos)
   └─ Entidades com comportamento (não apenas dados)
   └─ Value Objects imutáveis
   └─ Regras de negócio concentradas aqui

2️⃣ CAMADA DE APLICAÇÃO (Orquestração)
   └─ Services que coordenam fluxos
   └─ DTOs para transferência de dados
   └─ Interfaces (contratos)

3️⃣ CAMADA DE INFRAESTRUTURA (Detalhes técnicos)
   └─ Banco de dados
   └─ APIs externas
   └─ Cache, Logging, etc
```

**Benefício:** Mudanças no banco de dados não afetam a lógica de negócio!

---

### 2️⃣ Value Object vs Entity

```text
┌──────────────────────────────────┐     ┌──────────────────────────────────┐
│       VALUE OBJECT               │     │          ENTITY                  │
├──────────────────────────────────┤     ├──────────────────────────────────┤
│ CPF: "123.456.789-00"            │     │ Cliente ID: "abc-123"            │
│                                  │     │ Nome: "João Silva"               │
│ Características:                 │     │ CPF: "123.456.789-00"            │
│ ✓ Sem ID próprio                 │     │ Email: "joao@example.com"        │
│ ✓ Definido apenas pelo valor     │     │                                  │
│ ✓ Imutável (não muda)            │     │ Características:                 │
│ ✓ Comparação por valor           │     │ ✓ TEM ID (identidade única)      │
│ ✓ Reutilizável em várias entidades│    │ ✓ Identificado por ID            │
│                                  │     │ ✓ Mutável (pode mudar estado)    │
│ Exemplos:                        │     │ ✓ Comparação por ID              │
│ - CPF, Email, Telefone           │     │ ✓ Ciclo de vida (criar→update)   │
│ - Moeda, Cor, Status             │     │                                  │
│ - Dimensão, Peso                 │     │ Exemplos:                        │
└──────────────────────────────────┘     │ - Cliente, Produto, Pedido       │
                                         │ - Usuario, Conta, Transacao      │
                                         └──────────────────────────────────┘

COMPARAÇÃO PRÁTICA:

Dois CPFs: "12345678900"
cpf1 = new Cpf("12345678900")
cpf2 = new Cpf("12345678900")
cpf1 == cpf2  // TRUE! São idênticos

Dois Clientes: mesmo CPF
cliente1.Id = "abc-123"
cliente2.Id = "xyz-789"
cliente1 == cliente2  // FALSE! IDs diferentes
```

---

### 3️⃣ Exceção de Domínio vs Infraestrutura

```text
REQUEST HTTP
    ↓
┌─────────────────────────────────────┐
│  Validar Regra de Negócio           │
└─────────────────────────────────────┘
    ↓
    ├─ ❌ CPF inválido? 
    │      └─ DomainException ("CPF inválido")
    │         └─ Response: 400 Bad Request
    │
    └─ ✅ CPF válido
       └─ Tentar salvar no BD
          └─ 🔴 Erro de conexão?
             └─ InfrastructureException
             └─ Response: 500 Internal Server Error

BENEFÍCIO:
✅ API sabe a diferença entre erro de negócio (cliente errou) 
   vs erro de sistema (servidor quebrou)
```

---

### 4️⃣ Record Type no C# 14

```csharp
// ❌ ANTES (C# 8): Muita repetição
public class Cpf
{
    public string Numero { get; init; }
    
    public override bool Equals(object obj)
    {
        if (obj is not Cpf other) return false;
        return Numero == other.Numero;
    }
    
    public override int GetHashCode() => Numero.GetHashCode();
}

// ✅ DEPOIS (C# 9+): Record faz a mágica
public record Cpf
{
    public string Numero { get; init; }
    
    // Equals, GetHashCode, ToString gerados automaticamente!
}
```

**Record vs Class:**

- `record` = focado em **valor** (dados imutáveis)
- `class` = focado em **identidade** (comportamento)

Para Value Objects, sempre use `record`!

---

### 5️⃣ Otimização com Span<T> (Zero-Allocation)

```csharp
// ❌ ANTES: Cria strings temporárias (caro!)
string cleaned = "";
foreach (char c in numero)
{
    if (char.IsDigit(c))
        cleaned += c;  // Aloca nova string a cada iteração!
}

// ✅ DEPOIS: Stack allocation (ultra-rápido!)
Span<char> cleaned = stackalloc char[11];
int count = 0;
foreach (char c in numero)
{
    if (char.IsDigit(c) && count < 11)
        cleaned[count++] = c;  // Sem alocações!
}

BENEFÍCIO:
- Sem garbage collection
- Microsegundos de diferença (10ns vs 100ns)
- Em microsserviço com 10k requisições/s, economiza CPU!
```

---

## 🔍 Detalhes: Implementação Passo-a-Passo

### PASSO 1: Criar DomainException

📁 **Localização:** `src/NexusEcommerce.Usuario.Domain/Exceptions/DomainException.cs`

```csharp
namespace NexusEcommerce.Usuario.Domain.Exceptions;

/// <summary>
/// Exceção de domínio: representa violação de uma regra de negócio.
/// 
/// Uso:
/// - Quando CPF é inválido
/// - Quando Email não tem @ 
/// - Quando CEP não tem 8 dígitos
/// 
/// No Middleware, DomainException → HTTP 400 Bad Request
/// Outras exceções → HTTP 500 Internal Server Error
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Inicializa uma nova instância com mensagem de erro.
    /// </summary>
    /// <param name="message">Descrição da violação de regra</param>
    public DomainException(string message) : base(message)
    {
    }
}
```

**Por que uma Exception própria?**

- Permite que o middleware diferencie erros de negócio (400) de sistema (500)
- Facilita testes (Mock pode verificar `throw DomainException`)
- Documenta claramente quais exceptions representam regras

---

### PASSO 2: Criar Cpf como Value Object

📁 **Localização:** `src/NexusEcommerce.Usuario.Domain/ValueObjects/Cpf.cs`

```csharp
using System.Diagnostics.CodeAnalysis;
using NexusEcommerce.Usuario.Domain.Exceptions;

namespace NexusEcommerce.Usuario.Domain.ValueObjects;

/// <summary>
/// Cpf: Value Object que representa Cadastro de Pessoa Física.
/// 
/// ✓ Imutável: Depois de criado, não pode mudar
/// ✓ Validado: Verifica dígitos verificadores
/// ✓ Record: Comparação por valor, não por referência
/// 
/// Exemplo:
/// var cpf = new Cpf("123.456.789-00");
/// var cpf2 = new Cpf("12345678900");
/// cpf == cpf2  // TRUE (mesmo valor)
/// </summary>
public record Cpf
{
    /// <summary>
    /// Número do CPF sem formatação (11 dígitos).
    /// Ex: "12345678900"
    /// </summary>
    public string Numero { get; init; }

    /// <summary>
    /// Construtor que valida e normaliza o CPF.
    /// 
    /// Aceita: "123.456.789-00" ou "12345678900"
    /// Valida: Dígitos verificadores
    /// Lança: DomainException se inválido
    /// </summary>
    /// <param name="numero">CPF com ou sem formatação</param>
    /// <exception cref="DomainException">CPF inválido</exception>
    public Cpf(string numero)
    {
        // 1️⃣ Validação nula
        ArgumentNullException.ThrowIfNullOrWhiteSpace(numero);

        // 2️⃣ Limpeza com ZERO alocações (Stack)
        Span<char> cleaned = stackalloc char[11];
        int count = 0;

        foreach (char c in numero)
        {
            if (char.IsDigit(c) && count < 11)
                cleaned[count++] = c;
        }

        // 3️⃣ Validação de quantidade e algoritmo
        if (count != 11 || !IsValid(cleaned))
            throw new DomainException(
                $"O CPF informado '{numero}' é inválido. " +
                "Deve ter 11 dígitos com dígitos verificadores válidos."
            );

        // 4️⃣ Armazenar sem formatação
        Numero = cleaned.ToString();
    }

    /// <summary>
    /// Valida o CPF usando algoritmo oficial da Receita Federal.
    /// 
    /// Regras:
    /// 1. Não pode ter todos os dígitos iguais (ex: 11111111111)
    /// 2. Calcula primeiro dígito verificador
    /// 3. Calcula segundo dígito verificador
    /// </summary>
    private static bool IsValid(ReadOnlySpan<char> cpf)
    {
        if (cpf.Length != 11)
            return false;

        // Regra 1: Todos os dígitos iguais = inválido
        bool allEqual = true;
        for (int i = 1; i < 11; i++)
        {
            if (cpf[i] != cpf[0])
            {
                allEqual = false;
                break;
            }
        }

        if (allEqual)
            return false;

        // Regra 2: Primeiro dígito verificador
        int[] multiplicador1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        int soma = 0;

        for (int i = 0; i < 9; i++)
        {
            int digit = cpf[i] - '0';
            soma += digit * multiplicador1[i];
        }

        int resto = soma % 11;
        int d1 = resto < 2 ? 0 : 11 - resto;

        if ((cpf[9] - '0') != d1)
            return false;

        // Regra 3: Segundo dígito verificador
        int[] multiplicador2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        soma = 0;

        for (int i = 0; i < 10; i++)
        {
            int digit = cpf[i] - '0';
            soma += digit * multiplicador2[i];
        }

        resto = soma % 11;
        int d2 = resto < 2 ? 0 : 11 - resto;

        return (cpf[10] - '0') == d2;
    }

    /// <summary>
    /// Retorna CPF formatado: "123.456.789-00"
    /// </summary>
    public string ObterFormatado() =>
        $"{Numero[..3]}.{Numero[3..6]}.{Numero[6..9]}-{Numero[9..]}";

    /// <summary>
    /// ToString retorna apenas números (útil para logs, BD, etc).
    /// </summary>
    public override string ToString() => Numero;
}
```

**Checklist da implementação:**

- ✅ `record` (não `class`)
- ✅ `init` (propriedade imutável)
- ✅ `Span<char>` (zero allocation)
- ✅ Validação de dígitos verificadores
- ✅ Exceção customizada (DomainException)
- ✅ XML documentation completa

---

### PASSO 3: Criar Entidade Cliente

📁 **Localização:** `src/NexusEcommerce.Usuario.Domain/Entities/Cliente.cs`

```csharp
using NexusEcommerce.Usuario.Domain.Exceptions;
using NexusEcommerce.Usuario.Domain.ValueObjects;

namespace NexusEcommerce.Usuario.Domain.Entities;

/// <summary>
/// Cliente: Entidade do domínio representando uma pessoa física cadastrada.
/// 
/// ✓ Tem ID (identidade única)
/// ✓ Estado protegido (private set)
/// ✓ Comportamento (métodos de negócio)
/// ✓ Validação de regras
/// 
/// Ciclo de vida:
/// 1. Construtor: IdentityId + Nome + CPF + Email
/// 2. AtribuirEndereco: Preenche endereço na etapa 2
/// 3. (Futuros métodos: AtualizarEmail, Desativar, etc)
/// </summary>
public class Cliente
{
    /// <summary>
    /// ID único da entidade (gerado automaticamente).
    /// Usado apenas internamente no microsserviço.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// ID do usuário no ASP.NET Identity (IdentityUser.Id).
    /// Vincula este Cliente ao usuário autenticado.
    /// </summary>
    public string IdentityId { get; private set; } = string.Empty;

    /// <summary>
    /// Nome completo da pessoa física.
    /// </summary>
    public string NomeCompleto { get; private set; } = string.Empty;

    /// <summary>
    /// CPF: Value Object imutável que valida CPF.
    /// Não pode ser nulo após construção.
    /// </summary>
    public Cpf Cpf { get; private set; } = null!;

    /// <summary>
    /// Email do cliente (normalizado em lowercase).
    /// </summary>
    public string Email { get; private set; } = string.Empty;

    // ─────────────────────────────────────────────────────
    // ENDEREÇO (Opcional até etapa 2)
    // ─────────────────────────────────────────────────────

    /// <summary>
    /// CEP no formato "12345-678" ou "12345678".
    /// </summary>
    public string? Cep { get; private set; }

    /// <summary>
    /// Rua/Avenida/etc.
    /// </summary>
    public string? Logradouro { get; private set; }

    /// <summary>
    /// Bairro.
    /// </summary>
    public string? Bairro { get; private set; }

    /// <summary>
    /// Cidade/Município.
    /// </summary>
    public string? Cidade { get; private set; }

    /// <summary>
    /// Estado (UF).
    /// </summary>
    public string? Estado { get; private set; }

    /// <summary>
    /// Número do endereço.
    /// </summary>
    public string? NumeroEndereco { get; private set; }

    // ─────────────────────────────────────────────────────
    // CONSTRUTORES
    // ─────────────────────────────────────────────────────

    /// <summary>
    /// Construtor vazio (OBRIGATÓRIO para Entity Framework).
    /// Nunca chame diretamente! Use a factory ou o construtor com parâmetros.
    /// </summary>
    protected Cliente() { }

    /// <summary>
    /// Construtor: Cria um novo Cliente validando regras de negócio.
    /// 
    /// Validações:
    /// - IdentityId não pode ser nulo
    /// - NomeCompleto não pode ser nulo
    /// - Email deve ter @
    /// - CPF é validado pelo Value Object
    /// 
    /// Lança: DomainException se alguma regra for violada.
    /// </summary>
    public Cliente(
        string identityId,
        string nomeCompleto,
        string cpf,
        string email)
    {
        // Validação 1: IdentityId
        ArgumentNullException.ThrowIfNullOrWhiteSpace(identityId);

        // Validação 2: NomeCompleto
        ArgumentNullException.ThrowIfNullOrWhiteSpace(nomeCompleto);

        // Validação 3: Email
        if (!email.Contains('@'))
            throw new DomainException(
                "E-mail com formato inválido. Deve conter '@'."
            );

        // Validação 4: CPF (Value Object faz a validação)
        // Se CPF for inválido, Cpf lança DomainException

        IdentityId = identityId;
        NomeCompleto = nomeCompleto;
        Email = email.ToLower().Trim();
        Cpf = new Cpf(cpf);
    }

    // ─────────────────────────────────────────────────────
    // COMPORTAMENTO
    // ─────────────────────────────────────────────────────

    /// <summary>
    /// Atribui endereço ao cliente (etapa 2 do onboarding).
    /// 
    /// Validações:
    /// - CEP deve ter no mínimo 8 dígitos
    /// 
    /// Regra: O CEP é a "chave" do endereço. Se inválido, não atribui.
    /// </summary>
    public void AtribuirEndereco(
        string cep,
        string logradouro,
        string bairro,
        string cidade,
        string estado,
        string numero)
    {
        // Validação: CEP é obrigatório
        if (string.IsNullOrWhiteSpace(cep) || cep.Length < 8)
            throw new DomainException(
                "CEP inválido. Deve ter no mínimo 8 dígitos."
            );

        // Armazenar endereço
        Cep = cep;
        Logradouro = logradouro;
        Bairro = bairro;
        Cidade = cidade;
        Estado = estado;
        NumeroEndereco = numero;
    }

    /// <summary>
    /// Valida se o cliente tem endereço completo.
    /// </summary>
    public bool TemEnderecoCompleto() =>
        !string.IsNullOrWhiteSpace(Cep) &&
        !string.IsNullOrWhiteSpace(Logradouro) &&
        !string.IsNullOrWhiteSpace(Cidade) &&
        !string.IsNullOrWhiteSpace(Estado);
}
```

**Princípios aplicados:**

- ✅ `private set` - Estado protegido (só muda via construtor ou métodos)
- ✅ `protected` - Construtor vazio para EF Core
- ✅ Value Object (Cpf) encapsulado
- ✅ Métodos de negócio (AtribuirEndereco, TemEnderecoCompleto)
- ✅ Validação de regras no construtor

---

## ✅ Resultado Esperado

### Criação de CPF Válido

```csharp
// ✅ Aceita formatado
var cpf1 = new Cpf("123.456.789-09");
Console.WriteLine(cpf1.Numero);           // "12345678909"
Console.WriteLine(cpf1.ObterFormatado()); // "123.456.789-09"

// ✅ Aceita sem formatação
var cpf2 = new Cpf("12345678909");
Console.WriteLine(cpf2 == cpf1);          // TRUE (mesmo valor)
```

### Validação de CPF Inválido

```csharp
// ❌ CPF com todos dígitos iguais
try { new Cpf("11111111111"); }
catch (DomainException ex)
{
    Console.WriteLine(ex.Message);
    // "O CPF informado '11111111111' é inválido. 
    //  Deve ter 11 dígitos com dígitos verificadores válidos."
}

// ❌ CPF com dígitos verificadores errados
try { new Cpf("123.456.789-00"); }
catch (DomainException ex)
{
    Console.WriteLine(ex.Message);
    // "O CPF informado é inválido."
}

// ❌ CPF com menos de 11 dígitos
try { new Cpf("1234567890"); }
catch (DomainException ex) { }
```

### Criação de Cliente

```csharp
// ✅ Cliente válido
var cliente = new Cliente(
    identityId: "user-123",
    nomeCompleto: "João Silva",
    cpf: "12345678909",
    email: "joao@example.com"
);

Console.WriteLine(cliente.NomeCompleto);      // "João Silva"
Console.WriteLine(cliente.Email);             // "joao@example.com"
Console.WriteLine(cliente.Cpf.Numero);        // "12345678909"

// ❌ Tentar modificar: ERRO!
// cliente.Cpf = new Cpf("98765432100");      // ERRO: init-only
// cliente.Email = "outro@example.com";       // ERRO: private set
```

### Atribuir Endereço

```csharp
var cliente = new Cliente(
    "user-123", "João Silva", "12345678909", "joao@example.com"
);

// ✅ Atribuir endereço
cliente.AtribuirEndereco(
    cep: "01310-100",
    logradouro: "Avenida Paulista",
    bairro: "Bela Vista",
    cidade: "São Paulo",
    estado: "SP",
    numero: "1000"
);

Console.WriteLine(cliente.TemEnderecoCompleto()); // TRUE

// ❌ Tentar atribuir com CEP inválido
try
{
    cliente.AtribuirEndereco("123", "Rua A", "Centro", "SP", "SP", "100");
}
catch (DomainException ex)
{
    Console.WriteLine(ex.Message);
    // "CEP inválido. Deve ter no mínimo 8 dígitos."
}
```

---

## 📝 Arquivo Completo (Pronto para Copiar)

### Estrutura de Pasta Necessária

```text
src/NexusEcommerce.Usuario.Domain/
├── Exceptions/
│   └── DomainException.cs          ← CRIAR
├── ValueObjects/
│   └── Cpf.cs                       ← CRIAR
└── Entities/
    └── Cliente.cs                   ← CRIAR
```

### 1. DomainException.cs

```csharp
namespace NexusEcommerce.Usuario.Domain.Exceptions;

/// <summary>
/// Exceção de domínio: representa violação de regra de negócio.
/// Permite que a API trate erros de domínio (400) separado de erros
/// de infraestrutura (500) no middleware de exceções.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
```

### 2. Cpf.cs

```csharp
using System.Diagnostics.CodeAnalysis;
using NexusEcommerce.Usuario.Domain.Exceptions;

namespace NexusEcommerce.Usuario.Domain.ValueObjects;

public record Cpf
{
    public string Numero { get; init; }

    public Cpf(string numero)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(numero);

        Span<char> cleaned = stackalloc char[11];
        int count = 0;
        foreach (char c in numero)
        {
            if (char.IsDigit(c) && count < 11)
                cleaned[count++] = c;
        }

        if (count != 11 || !IsValid(cleaned))
            throw new DomainException(
                $"O CPF informado '{numero}' é inválido. " +
                "Deve ter 11 dígitos com dígitos verificadores válidos."
            );

        Numero = cleaned.ToString();
    }

    private static bool IsValid(ReadOnlySpan<char> cpf)
    {
        if (cpf.Length != 11)
            return false;

        bool allEqual = true;
        for (int i = 1; i < 11; i++)
        {
            if (cpf[i] != cpf[0])
            {
                allEqual = false;
                break;
            }
        }

        if (allEqual)
            return false;

        int[] multiplicador1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        int soma = 0;

        for (int i = 0; i < 9; i++)
        {
            int digit = cpf[i] - '0';
            soma += digit * multiplicador1[i];
        }

        int resto = soma % 11;
        int d1 = resto < 2 ? 0 : 11 - resto;

        if ((cpf[9] - '0') != d1)
            return false;

        int[] multiplicador2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        soma = 0;

        for (int i = 0; i < 10; i++)
        {
            int digit = cpf[i] - '0';
            soma += digit * multiplicador2[i];
        }

        resto = soma % 11;
        int d2 = resto < 2 ? 0 : 11 - resto;

        return (cpf[10] - '0') == d2;
    }

    public string ObterFormatado() =>
        $"{Numero[..3]}.{Numero[3..6]}.{Numero[6..9]}-{Numero[9..]}";

    public override string ToString() => Numero;
}
```

### 3. Cliente.cs

```csharp
using NexusEcommerce.Usuario.Domain.Exceptions;
using NexusEcommerce.Usuario.Domain.ValueObjects;

namespace NexusEcommerce.Usuario.Domain.Entities;

public class Cliente
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string IdentityId { get; private set; } = string.Empty;
    public string NomeCompleto { get; private set; } = string.Empty;
    public Cpf Cpf { get; private set; } = null!;
    public string Email { get; private set; } = string.Empty;

    // Endereço (Etapa 2)
    public string? Cep { get; private set; }
    public string? Logradouro { get; private set; }
    public string? Bairro { get; private set; }
    public string? Cidade { get; private set; }
    public string? Estado { get; private set; }
    public string? NumeroEndereco { get; private set; }

    protected Cliente() { }

    public Cliente(
        string identityId,
        string nomeCompleto,
        string cpf,
        string email)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(identityId);
        ArgumentNullException.ThrowIfNullOrWhiteSpace(nomeCompleto);

        if (!email.Contains('@'))
            throw new DomainException(
                "E-mail com formato inválido. Deve conter '@'."
            );

        IdentityId = identityId;
        NomeCompleto = nomeCompleto;
        Email = email.ToLower().Trim();
        Cpf = new Cpf(cpf);
    }

    public void AtribuirEndereco(
        string cep,
        string logradouro,
        string bairro,
        string cidade,
        string estado,
        string numero)
    {
        if (string.IsNullOrWhiteSpace(cep) || cep.Length < 8)
            throw new DomainException(
                "CEP inválido. Deve ter no mínimo 8 dígitos."
            );

        Cep = cep;
        Logradouro = logradouro;
        Bairro = bairro;
        Cidade = cidade;
        Estado = estado;
        NumeroEndereco = numero;
    }

    public bool TemEnderecoCompleto() =>
        !string.IsNullOrWhiteSpace(Cep) &&
        !string.IsNullOrWhiteSpace(Logradouro) &&
        !string.IsNullOrWhiteSpace(Cidade) &&
        !string.IsNullOrWhiteSpace(Estado);
}
```

---

## 🧪 Testes Unitários

### 1. Testes para Cpf

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/ValueObjects/CpfTests.cs`

```csharp
using NexusEcommerce.Usuario.Domain.Exceptions;
using NexusEcommerce.Usuario.Domain.ValueObjects;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.ValueObjects;

public class CpfTests
{
    [Fact]
    public void Cpf_ComValorValido_DeveCriarComSucesso()
    {
        // Arrange
        string cpfValido = "12345678909";

        // Act
        var cpf = new Cpf(cpfValido);

        // Assert
        cpf.Numero.Should().Be(cpfValido);
    }

    [Fact]
    public void Cpf_ComFormatacao_DeveRemoverFormatacoesEValidar()
    {
        // Arrange
        string cpfFormatado = "123.456.789-09";

        // Act
        var cpf = new Cpf(cpfFormatado);

        // Assert
        cpf.Numero.Should().Be("12345678909");
        cpf.ObterFormatado().Should().Be(cpfFormatado);
    }

    [Fact]
    public void Cpf_ComTodosDgitosIguais_DeveThrow()
    {
        // Arrange
        string cpfInvalido = "11111111111";

        // Act
        Action act = () => new Cpf(cpfInvalido);

        // Assert
        act.Should()
            .Throw<DomainException>()
            .WithMessage($"*O CPF informado '{cpfInvalido}' é inválido*");
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("22222222222")]
    [InlineData("99999999999")]
    public void Cpf_ComDgitosRepetidos_DeveThrow(string cpf)
    {
        // Act
        Action act = () => new Cpf(cpf);

        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cpf_ComTamanhoInsuficiente_DeveThrow()
    {
        // Arrange
        string cpfPequeno = "1234567890";

        // Act
        Action act = () => new Cpf(cpfPequeno);

        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cpf_ComValorNulo_DeveThrow()
    {
        // Act
        Action act = () => new Cpf(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Cpf_ComMesmoValor_DeveSerIgual()
    {
        // Arrange
        var cpf1 = new Cpf("12345678909");
        var cpf2 = new Cpf("12345678909");

        // Act & Assert
        (cpf1 == cpf2).Should().BeTrue();
        cpf1.Equals(cpf2).Should().BeTrue();
    }
}
```

### 2. Testes para Cliente

📁 **Localização:** `tests/NexusEcommerce.Usuario.Tests.Unit/Entities/ClienteTests.cs`

```csharp
using NexusEcommerce.Usuario.Domain.Entities;
using NexusEcommerce.Usuario.Domain.Exceptions;
using Xunit;
using FluentAssertions;

namespace NexusEcommerce.Usuario.Tests.Unit.Entities;

public class ClienteTests
{
    [Fact]
    public void Cliente_ComDadosValidos_DeveCriarComSucesso()
    {
        // Arrange
        var identityId = "user-123";
        var nome = "João Silva";
        var cpf = "12345678909";
        var email = "joao@example.com";

        // Act
        var cliente = new Cliente(identityId, nome, cpf, email);

        // Assert
        cliente.IdentityId.Should().Be(identityId);
        cliente.NomeCompleto.Should().Be(nome);
        cliente.Cpf.Numero.Should().Be(cpf);
        cliente.Email.Should().Be(email.ToLower());
    }

    [Fact]
    public void Cliente_ComEmailSemArroba_DeveThrow()
    {
        // Arrange
        var emailInvalido = "joaoexample.com";

        // Act
        Action act = () => new Cliente("user-123", "João", "12345678909", emailInvalido);

        // Assert
        act.Should()
            .Throw<DomainException>()
            .WithMessage("*E-mail com formato inválido*");
    }

    [Fact]
    public void Cliente_ComIdentityIdNulo_DeveThrow()
    {
        // Act
        Action act = () => new Cliente(null!, "João", "12345678909", "joao@test.com");

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Cliente_AtribuirEndereco_DeveFuncionar()
    {
        // Arrange
        var cliente = new Cliente("user-123", "João", "12345678909", "joao@test.com");

        // Act
        cliente.AtribuirEndereco(
            cep: "01310100",
            logradouro: "Avenida Paulista",
            bairro: "Bela Vista",
            cidade: "São Paulo",
            estado: "SP",
            numero: "1000"
        );

        // Assert
        cliente.Cep.Should().Be("01310100");
        cliente.Cidade.Should().Be("São Paulo");
        cliente.TemEnderecoCompleto().Should().BeTrue();
    }

    [Fact]
    public void Cliente_AtribuirEnderecoComCepPequeno_DeveThrow()
    {
        // Arrange
        var cliente = new Cliente("user-123", "João", "12345678909", "joao@test.com");

        // Act
        Action act = () => cliente.AtribuirEndereco(
            cep: "123",
            logradouro: "Rua A",
            bairro: "Centro",
            cidade: "SP",
            estado: "SP",
            numero: "100"
        );

        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cliente_SemEndereco_DeveRetornarFalse()
    {
        // Arrange
        var cliente = new Cliente("user-123", "João", "12345678909", "joao@test.com");

        // Act & Assert
        cliente.TemEnderecoCompleto().Should().BeFalse();
    }
}
```

---

## 🧪 Executar Testes

```powershell
# Rodar todos os testes
dotnet test

# Rodar apenas testes de Unit
dotnet test tests/NexusEcommerce.Usuario.Tests.Unit

# Rodar com verbose
dotnet test --logger "console;verbosity=detailed"

# Cobertura de código (requer ReportGenerator)
dotnet test /p:CollectCoverage=true
```

---

## 📋 Checklist de Implementação

- ✅ Arquivo `Exceptions/DomainException.cs` criado
- ✅ Arquivo `ValueObjects/Cpf.cs` criado com:
  - ✅ `record` type
  - ✅ Validação de algoritmo (dígitos verificadores)
  - ✅ `Span<T>` para zero-allocation
  - ✅ Método `ObterFormatado()`
  - ✅ XML documentation
- ✅ Arquivo `Entities/Cliente.cs` criado com:
  - ✅ `private set` em todas as propriedades
  - ✅ `protected` construtor vazio (para EF)
  - ✅ Construtor com validações
  - ✅ Método `AtribuirEndereco()` com validações
  - ✅ Método `TemEnderecoCompleto()`
- ✅ Testes unitários para Cpf (7 testes)
- ✅ Testes unitários para Cliente (6 testes)
- ✅ Todos os testes passando
- ✅ Solução compila sem warnings

---

## 🔧 Troubleshooting

### ❌ Erro: "Namespace does not exist"

```text
LikThe type or namespace name 'ValueObjects' does not exist
```

**Solução:** Criar pasta `ValueObjects` manualmente se não foi criada:

```powershell
New-Item -ItemType Directory -Path src/NexusEcommerce.Usuario.Domain/ValueObjects
```

---

### ❌ Erro: "CPF com 11 dígitos válidos ainda é rejeitado"

Verifique os dígitos verificadores:

```powershell
# Calcule os dígitos manualmente ou teste com CPF conhecido válido
# CPF de teste: 12345678909 (este é válido no código)
```

---

### ❌ Erro: "Cannot convert from 'Cpf' to 'string'"

Isso é esperado! Cpf é um Value Object (record), não string.

```csharp
// ❌ Errado
var email = cliente.Cpf;  // Cpf, não string

// ✅ Correto
var numero = cliente.Cpf.Numero;  // string
var formatado = cliente.Cpf.ObterFormatado();  // string formatado
```

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 03: Camada Infrastructure - DbContext e Configurations**

- Criar `ApplicationDbContext` (IdentityDbContext)
- Criar `ClienteConfiguration` (Fluent API)
- Mapear Value Object Cpf para coluna VARCHAR(11)
- Aplicar primeira migration

**AULA 01 - PASSO 04: Camada Application**

- Criar interfaces (IClienteService)
- Implementar DTOs (ClienteDto, CriarClienteRequest)
- Criar services com orquestração

**AULA 01 - PASSO 05: Camada API**

- Criar Controllers (ClientesController)
- Implementar endpoints (POST /clientes)
- JWT Authentication

---

## 📊 Resumo

```text
PASSO 02: Domain - Exceções e Value Objects
├─ ✅ DomainException.cs (1 classe)
├─ ✅ Cpf.cs (1 record com 140+ linhas)
├─ ✅ Cliente.cs (1 class com 150+ linhas)
├─ ✅ 13 testes unitários
├─ ✅ Encapsulamento rico (lógica na entidade)
├─ ✅ Zero dependências externas
└─ ✅ Pronto para ser reutilizado

Tempo estimado: 30-45 minutos
Dificuldade: ⭐⭐ (Moderada - conceitos novos)
Benefício: Fundação sólida para toda arquitetura
```

---

## 💡 Dicas Profissionais

1. **Sempre use `record` para Value Objects**
   ```csharp
   // ✅ Correto
   public record Cpf { ... }
   
   // ❌ Errado
   public class Cpf { ... }
   ```

2. **Private set é segurança**
   ```csharp
   // ✅ Protegido
   public string Email { get; private set; }
   
   // ❌ Vulnerável
   public string Email { get; set; }
   ```

3. **Exceção de domínio vs ArgumentException**
   ```csharp
   // ✅ Null = ArgumentNullException (Framework)
   ArgumentNullException.ThrowIfNullOrWhiteSpace(valor);
   
   // ✅ Regra de negócio = DomainException (Seu código)
   if (!email.Contains('@'))
       throw new DomainException("Email inválido");
   ```

4. **Span<T> para otimização crítica**
   ```csharp
   // Use apenas se performance é crítica
   // Se for "apenas" uma vez por request, String é ok
   Span<char> buffer = stackalloc char[11];  // Stack allocation
   ```

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 02 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 Foundation completa! Agora vamos para Infrastructure com DbContext e Mappings! 🚀**
