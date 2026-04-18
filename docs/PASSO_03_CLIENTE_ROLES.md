# 📋 PASSO 3: Modificar Entidade Cliente para Incluir Roles

## 🎯 Objetivo

Adicionar a propriedade **Role** à entidade `Cliente`, permitindo que cada usuário tenha um papel (Cliente, Moderador ou Administrador) no sistema.

Também implementaremos um método chamado **AtribuirRole()** que respeita as regras de negócio.

---

## 📂 Arquivo a Modificar

```
src/
└── NexusEcommerce.Usuario.Domain/
    └── Entities/
        └── Cliente.cs  ✅ MODIFICAR
```

---

## 📚 Conceito: O que é Role no Cliente?

Uma **role (papel)** é um atributo que define **que tipo de acesso** um usuário tem no sistema.

### Antes do PASSO 3:
```
Cliente
├── Id
├── IdentityId
├── NomeCompleto
├── Email
├── Cpf
└── Endereço (opcional)

❌ PROBLEMA: Não há forma de distinguir permissões
    Todos os usuários têm os mesmos acessos
```

### Depois do PASSO 3:
```
Cliente
├── Id
├── IdentityId
├── NomeCompleto
├── Email
├── Cpf
├── Endereço (opcional)
└── Role  ✅ NOVO
    ├── Cliente = 0 (acesso básico)
    ├── Moderador = 1 (acesso intermediário)
    └── Administrador = 2 (acesso total)

✅ BENEFÍCIO: Controle de acesso granular
```

---

## 🔍 O que Será Adicionado

### 1. Propriedade `Role`

```csharp
public UserRole Role { get; private set; } = UserRole.Cliente;
```

**Características:**
- Tipo: `UserRole` (enum que criamos no PASSO 1)
- Acesso: `private set` (não pode ser alterada diretamente, apenas pelo método AtribuirRole())
- Padrão: `UserRole.Cliente` (todo novo usuário começa como Cliente)
- Armazenamento: String no banco de dados

### 2. Método `AtribuirRole()`

```csharp
public void AtribuirRole(UserRole novaRole)
{
    // Validação: evita atribuir o mesmo role duas vezes
    if (novaRole == Role)
        throw new DomainException($"O usuário já possui o role {novaRole}");
    
    // Se OK: atualiza o role
    Role = novaRole;
}
```

**Características:**
- **Encapsulamento**: A única forma de mudar role é através deste método
- **Validação**: Impede operações desnecessárias (atribuir o mesmo role)
- **Regra de negócio**: Está no DOMÍNIO (não na camada de aplicação)
- **Segurança**: Quem pode chamar este método será controlado pelo controller

---

## 💡 Fluxo de Uso

### Cenário 1: Novo Usuário (Padrão)
```csharp
// Quando criamos um novo cliente
var cliente = new Cliente(
    identityId: "user-123",
    nomeCompleto: "João Silva",
    cpf: "123.456.789-00",
    email: "joao@example.com");

// Automaticamente, Role é definido como Cliente (0)
Console.WriteLine(cliente.Role); // Output: Cliente
```

### Cenário 2: Promover para Moderador
```csharp
// Admin promove usuário para Moderador
try
{
    cliente.AtribuirRole(UserRole.Moderador);
    Console.WriteLine(cliente.Role); // Output: Moderador
}
catch (DomainException ex)
{
    Console.WriteLine(ex.Message); // "O usuário já possui o role Moderador"
}
```

### Cenário 3: Tentar Atribuir Mesmo Role (Erro)
```csharp
// Se o usuário já é Moderador
if (cliente.Role == UserRole.Moderador)
{
    try
    {
        // Tentar atribuir Moderador novamente
        cliente.AtribuirRole(UserRole.Moderador);
    }
    catch (DomainException ex)
    {
        // Lança exceção: "O usuário já possui o role Moderador"
        Console.WriteLine(ex.Message);
    }
}
```

---

## 🔐 Segurança: Por que isso importa?

### ❌ SEM Controle de Role:
```csharp
// Todos podem fazer tudo
var listaUsuarios = dbContext.Clientes.ToList();  // ❌ Qualquer um consegue
var admin = dbContext.Clientes.Where(x => x.Id == adminId).First();  // ❌ Segurança fraca
admin.Cpf = "000.000.000-00";  // ❌ Modificar dados de admin
```

### ✅ COM Controle de Role:
```csharp
[Authorize(Roles = "Administrador,Moderador")]  // ✅ Apenas admin e moderador
public async Task<IActionResult> ListarUsuarios() 
{
    var listaUsuarios = await dbContext.Clientes.ToListAsync();
    return Ok(listaUsuarios);
}

[Authorize(Roles = "Administrador")]  // ✅ Apenas admin
public async Task<IActionResult> AtribuirRole(Guid clienteId, UserRole novaRole)
{
    var cliente = await dbContext.Clientes.FindAsync(clienteId);
    cliente.AtribuirRole(novaRole);  // ✅ Validação no domínio também
    await dbContext.SaveChangesAsync();
    return Ok();
}
```

---

## 📊 Estrutura Resultante

```csharp
public class Cliente
{
    // Propriedades existentes
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string IdentityId { get; private set; } = string.Empty;
    public string NomeCompleto { get; private set; } = string.Empty;
    public Cpf Cpf { get; private set; } = null!;
    public string Email { get; private set; } = string.Empty;
    public string? Cep { get; private set; }
    public string? Logradouro { get; private set; }
    public string? Bairro { get; private set; }
    public string? Cidade { get; private set; }
    public string? Estado { get; private set; }
    public string? NumeroEndereco { get; private set; }
    
    // ✅ NOVO
    public UserRole Role { get; private set; } = UserRole.Cliente;
    
    // Construtores...
    // Métodos existentes...
    
    // ✅ NOVO
    public void AtribuirRole(UserRole novaRole)
    {
        if (novaRole == Role)
            throw new DomainException($"O usuário já possui o role {novaRole}");
        
        Role = novaRole;
    }
}
```

---

## 📝 Verificação de Sucesso

- ✅ Propriedade `Role` adicionada com tipo `UserRole`
- ✅ Padrão: `UserRole.Cliente`
- ✅ Método `AtribuirRole()` implementado
- ✅ Validação: não permite atribuir role igual ao atual
- ✅ Import: `using NexusEcommerce.Usuario.Domain.Enums;`
- ✅ Código compila sem erros
- ✅ Código comentado explicando cada linha

---

## 🎓 Por que `private set`?

```csharp
// ❌ INSEGURO: public set
public UserRole Role { get; set; } = UserRole.Cliente;

// Qualquer código poderia fazer:
cliente.Role = UserRole.Administrador;  // ❌ Sem validação!

// ✅ SEGURO: private set + método
public UserRole Role { get; private set; } = UserRole.Cliente;

public void AtribuirRole(UserRole novaRole)
{
    // Validações obrigatórias
    if (novaRole == Role)
        throw new DomainException(...);
    
    Role = novaRole;
}

// Agora, a única forma é:
cliente.AtribuirRole(UserRole.Administrador);  // ✅ Com validação!
```

---

## 🎓 Por que a validação no domínio?

```csharp
// ❌ ERRADO: Validação apenas no controller
[HttpPut("usuarios/{id}/role")]
public async Task<IActionResult> AtribuirRole(Guid id, string novoRole)
{
    var cliente = await service.GetClienteAsync(id);
    
    // Se esquecer desta validação em outro endpoint, falha na segurança
    if (cliente.Role.ToString() == novoRole)
        return BadRequest("Já possui este role");
    
    cliente.Role = novoRole;  // ❌ Sem garantia!
    return Ok();
}

// ✅ CERTO: Validação no domínio (sempre garantida)
[HttpPut("usuarios/{id}/role")]
public async Task<IActionResult> AtribuirRole(Guid id, string novoRole)
{
    var cliente = await service.GetClienteAsync(id);
    
    // Validação garantida aqui
    cliente.AtribuirRole(Enum.Parse<UserRole>(novoRole));
    await service.UpdateClienteAsync(cliente);
    return Ok();
}

// E em qualquer outro lugar que tentar usar:
cliente.AtribuirRole(UserRole.Cliente);  // ✅ Sempre validado!
```

Isso é chamado de **Domain-Driven Design (DDD)** - as regras de negócio ficam NO DOMÍNIO.

---

## 🔗 Próximos Passos

Após este passo, iremos para o **PASSO 4: Criar DTOs de Autenticação**, que são as estruturas de dados para respostas de login, refresh-token, etc.

