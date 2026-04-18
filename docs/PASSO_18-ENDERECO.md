# 📖 PASSO 18 - ENTIDADE ENDERECO COM RELAÇÃO 1:N

## 🎯 Objetivo

Transformar o modelo de dados de "um cliente, um endereço" para "um cliente, múltiplos endereços" (catálogo).

---

## 🔄 Mudança de Design

### ANTES (PASSO 16-17)
```
Cliente (Tabela)
├── Id
├── NomeCompleto
├── Cpf
├── Email
├── Cep           ← Um único endereço
├── Logradouro
├── Bairro
├── Cidade
├── Estado
└── NumeroEndereco
```

**Limitação**: Cliente não pode ter múltiplos endereços (só um CEP, uma rua, etc)

### AGORA (PASSO 18+)
```
Cliente (Tabela)                    Endereco (Tabela)
├── Id                              ├── Id
├── NomeCompleto                    ├── ClienteId (FK)
├── Cpf                             ├── Tipo (enum)
├── Email                           ├── Cep
├── Role                            ├── Logradouro
├── Ativo (NOVO)         ←────→     ├── Bairro
├── DataCriacao (NOVO)              ├── Cidade
├── DataAtualizacao (NOVO)          ├── Estado
└── Enderecos (Collection) ← 1:N    ├── Numero
                                    ├── Complemento
                                    ├── EhPrincipal
                                    ├── Ativo
                                    ├── DataCriacao
                                    └── DataAtualizacao
```

**Vantagem**: Um cliente pode ter 1, 2, 10 ou 100 endereços!

---

## 📝 Arquivos Criados

### 1. `Endereco.cs` (Entidade de Domínio)

**Localização**: `src/NexusEcommerce.Usuario.Domain/Entities/Endereco.cs`

**Responsabilidades**:
- Representar um endereço de um cliente
- Validar dados do endereço (CEP, logradouro, etc)
- Fornecer métodos de negócio (Editar, DeletarLogicamente, MarcarComoPrincipal)

**Propriedades principais**:
```csharp
public Guid Id { get; }                    // PK
public Guid ClienteId { get; }             // FK → Cliente
public TipoEndereco Tipo { get; }          // Enum: Residencial, Comercial, etc
public string Cep { get; }                 // "01310100"
public string Logradouro { get; }          // "Avenida Paulista"
public string Bairro { get; }              // "Bela Vista"
public string Cidade { get; }              // "São Paulo"
public string Estado { get; }              // "SP"
public string Numero { get; }              // "100"
public string? Complemento { get; }        // "Apto 42" (opcional)
public bool EhPrincipal { get; }           // Endereço padrão?
public bool Ativo { get; }                 // Soft delete
public DateTime DataCriacao { get; }       // Auditoria
public DateTime DataAtualizacao { get; }   // Auditoria
```

**Métodos de Domínio**:
```csharp
// Constructor (validações incluídas)
public Endereco(Guid clienteId, TipoEndereco tipo, string cep, 
    string logradouro, string bairro, string cidade, string estado, 
    string numero, string? complemento = null, bool ehPrincipal = false)

// Editar endereço
public void Editar(TipoEndereco tipo, string cep, string logradouro, ...)

// Deletar logicamente
public void DeletarLogicamente()

// Reativar
public void Reativar()

// Marcar como principal
public void MarcarComoPrincipal(bool ehPrincipal)
```

---

### 2. `TipoEndereco.cs` (Enum)

**Localização**: `src/NexusEcommerce.Usuario.Domain/Enums/TipoEndereco.cs`

**Valores**:
```csharp
public enum TipoEndereco
{
    Residencial = 0,   // Casa, apartamento
    Comercial = 1,     // Escritório, loja
    Cobranca = 2,      // Para notas fiscais
    Entrega = 3,       // Para pedidos
    Outro = 4          // Outros tipos
}
```

**Benefícios**:
- Type-safety: Não pode passar string "Residencial", deve usar enum
- Performance: Enum é armazenado como int no banco (mais rápido)
- Validação: Impossível ter tipo inválido

---

### 3. Refatoração de `Cliente.cs`

**Mudanças**:
```csharp
// NOVO: Collection de múltiplos endereços
public ICollection<Endereco> Enderecos { get; private set; } = new List<Endereco>();

// NOVO: Soft delete
public bool Ativo { get; private set; } = true;

// NOVO: Auditoria
public DateTime DataCriacao { get; private set; } = DateTime.UtcNow;
public DateTime DataAtualizacao { get; private set; } = DateTime.UtcNow;

// NOVO: Métodos de domínio
public void AdicionarEndereco(Endereco endereco) { ... }
public void DeletarLogicamente() { ... }
public void Editar(string nomeCompleto, string email) { ... }
public void Reativar() { ... }
```

---

## 🏗️ Conceitos-Chave

### 1. Relacionamento 1:N (One-to-Many)

**Um cliente tem muitos endereços:**

```csharp
// No Cliente
public ICollection<Endereco> Enderecos { get; }

// No Endereco
public Guid ClienteId { get; }
public Cliente Cliente { get; }
```

**Como funciona**:
- Cliente é o "lado 1" (um)
- Endereco é o "lado N" (muitos)
- Foreign Key: Endereco.ClienteId → Cliente.Id

**Exemplo prático**:
```csharp
var cliente = new Cliente(...);

var enderecoCobranca = new Endereco(
    clienteId: cliente.Id,
    tipo: TipoEndereco.Cobranca,
    cep: "01310100",
    logradouro: "Avenida Paulista",
    ...
);

var enderecoEntrega = new Endereco(
    clienteId: cliente.Id,
    tipo: TipoEndereco.Entrega,
    cep: "02100000",
    logradouro: "Rua Augusta",
    ...
);

cliente.AdicionarEndereco(enderecoCobranca);
cliente.AdicionarEndereco(enderecoEntrega);

// Agora cliente.Enderecos tem 2 itens!
```

### 2. Soft Delete

**Conceito**: "Deletar" sem remover do banco

```csharp
// HARD DELETE (remove do banco)
context.Clientes.Remove(cliente);
await context.SaveChangesAsync();
// Cliente realmente deletado - IMPOSSÍVEL recuperar

// SOFT DELETE (marca como deletado)
cliente.DeletarLogicamente();  // Ativo = false
await context.SaveChangesAsync();
// Cliente ainda existe no banco, mas Ativo = false
// Pode ser recuperado fazendo cliente.Reativar()
```

**Benefícios**:
- ✅ Auditoria: Sabemos quando e por quem foi deletado
- ✅ Recuperação: Pode ser reativado
- ✅ Histórico: Pedidos antigos ainda vinculam ao cliente
- ✅ Segurança: Não perde dados acidentalmente

### 3. Auditoria (DataCriacao, DataAtualizacao)

**Rastrear mudanças**:
```csharp
public DateTime DataCriacao { get; }      // Quando foi criado (nunca muda)
public DateTime DataAtualizacao { get; }  // Última modificação (muda sempre)

// Exemplo
var cliente = new Cliente(...)
// DataCriacao = 2024-04-13 10:30:00
// DataAtualizacao = 2024-04-13 10:30:00

// Depois de editar
cliente.Editar("Novo Nome", "novo@email.com");
// DataCriacao = 2024-04-13 10:30:00 (não muda)
// DataAtualizacao = 2024-04-13 15:45:00 (atualizado)
```

---

## 🗄️ Banco de Dados (Visualização)

```sql
-- Tabela Cliente (modificada)
CREATE TABLE Clientes (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    IdentityId VARCHAR(450) NOT NULL UNIQUE,
    NomeCompleto VARCHAR(150) NOT NULL,
    Cpf VARCHAR(11) NOT NULL UNIQUE,
    Email VARCHAR(100) NOT NULL,
    Role INT NOT NULL DEFAULT 0,
    Cep VARCHAR(9),  -- DEPRECATED, manter por compatibilidade
    Logradouro VARCHAR(200),  -- DEPRECATED
    Bairro VARCHAR(100),  -- DEPRECATED
    Cidade VARCHAR(100),  -- DEPRECATED
    Estado VARCHAR(2),  -- DEPRECATED
    NumeroEndereco VARCHAR(10),  -- DEPRECATED
    Ativo BIT NOT NULL DEFAULT 1,  -- NEW: Soft Delete
    DataCriacao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),  -- NEW: Auditoria
    DataAtualizacao DATETIME2 NOT NULL DEFAULT GETUTCDATE()  -- NEW: Auditoria
);

-- Tabela Endereco (NOVA)
CREATE TABLE Enderecos (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ClienteId UNIQUEIDENTIFIER NOT NULL,
    Tipo INT NOT NULL,  -- 0=Residencial, 1=Comercial, 2=Cobranca, 3=Entrega, 4=Outro
    Cep VARCHAR(10) NOT NULL,
    Logradouro VARCHAR(200) NOT NULL,
    Bairro VARCHAR(100) NOT NULL,
    Cidade VARCHAR(100) NOT NULL,
    Estado CHAR(2) NOT NULL,
    Numero VARCHAR(10) NOT NULL,
    Complemento VARCHAR(100),
    EhPrincipal BIT NOT NULL DEFAULT 0,
    Ativo BIT NOT NULL DEFAULT 1,
    DataCriacao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    DataAtualizacao DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    -- Foreign Key para Cliente
    CONSTRAINT FK_Enderecos_Cliente 
        FOREIGN KEY (ClienteId) 
        REFERENCES Clientes(Id) 
        ON DELETE CASCADE,
    
    -- Índices para performance
    INDEX IX_Enderecos_ClienteId_Ativo (ClienteId, Ativo),
    INDEX IX_Enderecos_ClienteId_Tipo (ClienteId, Tipo),
    INDEX IX_Enderecos_ClienteId_Principal (ClienteId, EhPrincipal)
);
```

---

## 📊 Exemplo de Dados

```sql
-- Cliente
INSERT INTO Clientes VALUES (
    '550e8400-e29b-41d4-a716-446655440000',  -- Id
    'auth0|507f1f77bcf86cd799439011',        -- IdentityId
    'João Silva',                             -- NomeCompleto
    '12345678900',                            -- Cpf
    'joao@example.com',                       -- Email
    0,                                        -- Role (Cliente)
    NULL, NULL, NULL, NULL, NULL, NULL,      -- Campos DEPRECATED
    1,                                        -- Ativo
    '2024-04-13 10:30:00',                   -- DataCriacao
    '2024-04-13 10:30:00'                    -- DataAtualizacao
);

-- Endereços do João
INSERT INTO Enderecos VALUES (
    '550e8400-e29b-41d4-a716-446655440001',
    '550e8400-e29b-41d4-a716-446655440000',  -- ClienteId (João)
    2,                                        -- Tipo (Cobranca)
    '01310100',
    'Avenida Paulista',
    'Bela Vista',
    'São Paulo',
    'SP',
    '100',
    'Apto 42',
    0,                                        -- EhPrincipal
    1,                                        -- Ativo
    '2024-04-13 10:35:00',
    '2024-04-13 10:35:00'
);

INSERT INTO Enderecos VALUES (
    '550e8400-e29b-41d4-a716-446655440002',
    '550e8400-e29b-41d4-a716-446655440000',  -- ClienteId (João)
    3,                                        -- Tipo (Entrega)
    '02100000',
    'Rua Augusta',
    'Centro',
    'São Paulo',
    'SP',
    '500',
    NULL,
    1,                                        -- EhPrincipal (principal)
    1,                                        -- Ativo
    '2024-04-13 10:40:00',
    '2024-04-13 10:40:00'
);
```

---

## 🔧 Como Testar Localmente

### 1. Verificar que entidades foram criadas
```bash
# Os arquivos devem existir
ls src/NexusEcommerce.Usuario.Domain/Entities/Endereco.cs
ls src/NexusEcommerce.Usuario.Domain/Enums/TipoEndereco.cs
```

### 2. Compilar sem erros
```bash
dotnet build
# Deve retornar: Build succeeded
```

### 3. Criar Migration (próximo passo)
```bash
# PASSO 19 (não fazer agora, apenas para referência)
dotnet ef migrations add Passo18_AdicionarEnderecoESoftDelete
```

---

## 📚 O Que Aprendemos

✅ Entidades do domínio com lógica de negócio encapsulada
✅ Relacionamentos 1:N (HasMany/HasOne)
✅ Soft delete pattern
✅ Auditoria de dados
✅ Enums para type-safety
✅ Collections em C#
✅ Validações no construtor

---

## 🎓 Para o Aluno

**Dica**: Cada arquivo criado segue um padrão:
- **Arquivo de Entidade** (Endereco.cs): Lógica de negócio
- **Arquivo de Enum** (TipoEndereco.cs): Valores permitidos
- **Modificações de Entidade Existente** (Cliente.cs): Relacionamentos

Padrão a seguir em futuros desafios! 🚀

---

**Próximo**: PASSO 19 - Entity Framework Configuration para Endereco
