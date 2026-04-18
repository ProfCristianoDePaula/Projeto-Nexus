# 📐 PASSO 28: DIAGRAMAS E VISUALIZAÇÕES

## 🗂️ Arquitetura de Banco de Dados

### Diagrama de Relacionamentos (ER Diagram)

```
┌─────────────────────────────────┐
│          CLIENTES               │
├─────────────────────────────────┤
│ 🔑 Id: uniqueidentifier         │
│ • IdentityId: string            │
│ • NomeCompleto: string          │
│ • Email: string                 │
│ • Cpf: string                   │
│ • Role: int (enum)              │
│ • Cep: string (DEPRECATED)      │
│ • Logradouro: string (DEPRECATED)│
│ • Bairro: string (DEPRECATED)   │
│ • Cidade: string (DEPRECATED)   │
│ • Estado: string (DEPRECATED)   │
│ • NumeroEndereco: string (DEPRECATED)│
│ ✨ • Ativo: bool (default=true) │ SOFT DELETE
│ ✨ • DataCriacao: datetime2      │ AUDITORIA
│ ✨ • DataAtualizacao: datetime2  │ AUDITORIA
└─────────────────────────────────┘
           1 ▲
             │
             │ 1:N (HasMany)
             │
        ┌─────────────────┐
        │ Collection      │
        │ Enderecos       │
        └─────────────────┘
             │
             │
             ▼ N
┌─────────────────────────────────┐
│         ENDERECOS               │
├─────────────────────────────────┤
│ 🔑 Id: uniqueidentifier         │
│ 🔗 ClienteId: uniqueidentifier  │ ← FK
│ • Tipo: int (enum)              │
│ • Cep: string                   │
│ • Logradouro: string            │
│ • Bairro: string                │
│ • Cidade: string                │
│ • Estado: char(2)               │
│ • Numero: string                │
│ • Complemento: string (nullable)│
│ • EhPrincipal: bool             │
│ • Ativo: bool (default=true)    │ SOFT DELETE
│ • DataCriacao: datetime2        │ AUDITORIA
│ • DataAtualizacao: datetime2    │ AUDITORIA
└─────────────────────────────────┘
```

---

## 🔄 Fluxo de Criação de Endereço

```
Cliente faz POST /api/clientes/{clienteId}/enderecos
                    ↓
        [EnderecoesController]
                    ↓
        Valida clienteId e request
                    ↓
        Busca cliente com Include(c => c.Enderecos)
                    ↓
        Cria novo Endereco via construtor
        (valida dados automaticamente)
                    ↓
        Chama cliente.AdicionarEndereco(endereco)
        (adiciona à collection)
                    ↓
        context.SaveChangesAsync()
                    ↓
        ┌─────────────────────────┐
        │  Banco de Dados         │
        │                         │
        │ INSERT INTO Enderecos:  │
        │ • Id: NEWID()           │
        │ • ClienteId: cliente.Id │
        │ • DataCriacao: GETUTCDATE() │
        │ • DataAtualizacao: GETUTCDATE() │
        │ • Ativo: 1 (true)       │
        └─────────────────────────┘
                    ↓
        Retorna 201 Created
        com Location header
```

---

## 🔍 Fluxo de Listagem com Soft Delete

```
Cliente faz GET /api/clientes/{clienteId}/enderecos
                    ↓
        [EnderecoesController]
                    ↓
        Valida clienteId
                    ↓
        Verifica se cliente existe e está ativo
                    ↓
        Query:
        context.Enderecos
            .Where(e => e.ClienteId == clienteId && e.Ativo)
            .OrderByDescending(e => e.EhPrincipal)
            .ThenByDescending(e => e.DataCriacao)
            .ToListAsync()
                    ↓
        ┌─────────────────────────────────────────┐
        │  SQL Gerado:                            │
        │                                         │
        │  SELECT *                               │
        │  FROM Enderecos                         │
        │  WHERE ClienteId = @clienteId           │
        │    AND Ativo = 1   ← QueryFilter auto! │
        │  ORDER BY EhPrincipal DESC,             │
        │           DataCriacao DESC              │
        └─────────────────────────────────────────┘
                    ↓
        Converte lista de Endereco → EnderecoListaDto
        via Mapster (.Adapt<List<EnderecoListaDto>>())
                    ↓
        Retorna 200 OK com array de DTOs
```

---

## ⚙️ Índices e Performance

### Índices Criados

```
Tabela: Enderecos
├── PK_Enderecos
│   └── Coluna: Id
│   └── Tipo: Primary Key (Clustered)
│   └── Uso: Chave primária, acesso rápido por ID
│
├── IX_Enderecos_ClienteId_Ativo
│   └── Colunas: ClienteId + Ativo
│   └── Tipo: Non-Clustered Composite Index
│   └── Uso: WHERE ClienteId = @id AND Ativo = 1
│   └── Query: ListarEnderecos, ObterEndereco
│
├── IX_Enderecos_ClienteId_Principal
│   └── Colunas: ClienteId + EhPrincipal
│   └── Tipo: Non-Clustered Composite Index
│   └── Uso: WHERE ClienteId = @id AND EhPrincipal = 1
│   └── Query: Buscar endereço principal de cliente
│
└── IX_Enderecos_ClienteId_Tipo
    └── Colunas: ClienteId + Tipo
    └── Tipo: Non-Clustered Composite Index
    └── Uso: WHERE ClienteId = @id AND Tipo = @tipo
    └── Query: Buscar endereço por tipo (Entrega, Cobrança)
```

### Análise de Performance

```
❌ SEM Índices:
SELECT * FROM Enderecos WHERE ClienteId = 'abc' AND Ativo = 1
└── Full table scan: O(n)

✅ COM Índices:
SELECT * FROM Enderecos WHERE ClienteId = 'abc' AND Ativo = 1
└── Index seek: O(log n) → 1000x mais rápido!
```

---

## 🔐 Soft Delete e Cascade Delete

### Exemplo: Deletar Cliente

```
Cliente.DeletarLogicamente()
            ↓
        Código:
        public void DeletarLogicamente()
        {
            this.Ativo = false;
            // Todos os endereços também são marcados como deletados
            foreach (var endereco in this.Enderecos)
            {
                endereco.DeletarLogicamente();
            }
        }
            ↓
        context.SaveChangesAsync()
            ↓
        ┌──────────────────────────────┐
        │  Banco de Dados              │
        │                              │
        │  UPDATE Clientes             │
        │  SET Ativo = 0               │
        │  WHERE Id = 'abc'            │
        │                              │
        │  UPDATE Enderecos            │
        │  SET Ativo = 0               │
        │  WHERE ClienteId = 'abc'     │
        │  (FK Cascade delete ativa)   │
        └──────────────────────────────┘
            ↓
        ✅ Dados NUNCA são removidos (auditoria preservada)
        ✅ QueryFilters automaticamente os filtram
        ✅ Se necessário, pode reativar via Reativar()
```

---

## 📊 Exemplo de Dados Após Migration

### Tabela: Clientes
```
Id                                   | IdentityId        | NomeCompleto      | Email              | Cpf         | Role | Ativo | DataCriacao         | DataAtualizacao
─────────────────────────────────────┼──────────────────┼──────────────────┼─────────────────────┼─────────────┼───────┼──────┼─────────────────────┼────────────────────
550e8400-e29b-41d4-a716-446655440000 | asp-net-user-123 | João Silva       | joao@email.com     | 12345678901 | 0     | 1     | 2026-04-14 16:50:00 | 2026-04-14 16:50:00
550e8400-e29b-41d4-a716-446655440001 | asp-net-user-124 | Maria Santos     | maria@email.com    | 98765432101 | 0     | 1     | 2026-04-14 16:51:00 | 2026-04-14 16:51:00
550e8400-e29b-41d4-a716-446655440002 | asp-net-user-125 | Pedro Oliveira   | pedro@email.com    | 55555555555 | 0     | 0     | 2026-04-14 16:52:00 | 2026-04-14 16:52:30 (deletado)
```

### Tabela: Enderecos
```
Id                                   | ClienteId                            | Tipo | Cep       | Logradouro              | Bairro      | Cidade    | Estado | Numero | Complemento | EhPrincipal | Ativo | DataCriacao         | DataAtualizacao
─────────────────────────────────────┼────────────────────────────────────┼──────┼───────────┼──────────────────────────┼─────────────┼───────────┼────────┼────────┼─────────────┼─────────────┼──────┼─────────────────────┼────────────────────
660e8400-e29b-41d4-a716-446655440000 | 550e8400-e29b-41d4-a716-446655440000 | 0    | 01310100  | Av. Paulista            | Bela Vista  | São Paulo | SP     | 1000   | Apto 1501   | 1           | 1     | 2026-04-14 16:50:15 | 2026-04-14 16:50:15
660e8400-e29b-41d4-a716-446655440001 | 550e8400-e29b-41d4-a716-446655440000 | 3    | 01230010  | Rua Augusta             | Centro      | São Paulo | SP     | 500    | Sala 301    | 0           | 1     | 2026-04-14 16:50:30 | 2026-04-14 16:50:30
660e8400-e29b-41d4-a716-446655440002 | 550e8400-e29b-41d4-a716-446655440001 | 2    | 02012100  | Rua XV de Novembro      | Centro      | Curitiba  | PR     | 250    | NULL        | 1           | 1     | 2026-04-14 16:51:15 | 2026-04-14 16:51:15
```

---

## 🧪 Testes de Cenários

### Cenário 1: Criar Endereço
```
POST /api/clientes/{clienteId}/enderecos
Content-Type: application/json

{
  "tipo": 0,
  "cep": "01310100",
  "logradouro": "Av. Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "1000",
  "complemento": "Apto 1501",
  "ehPrincipal": true
}

Resposta:
201 Created
Location: /api/clientes/{clienteId}/enderecos/{enderecoId}

{
  "id": "660e8400-e29b-41d4-a716-446655440000",
  "tipo": 0,
  "cep": "01310100",
  "logradouro": "Av. Paulista",
  ...
  "ehPrincipal": true,
  "ativo": true,
  "dataCriacao": "2026-04-14T16:50:15Z",
  "dataAtualizacao": "2026-04-14T16:50:15Z"
}
```

### Cenário 2: Listar Endereços
```
GET /api/clientes/{clienteId}/enderecos

Resposta:
200 OK

[
  {
    "id": "660e8400-e29b-41d4-a716-446655440000",
    "tipo": 0,
    "logradouro": "Av. Paulista",
    "numero": "1000",
    "cidade": "São Paulo",
    "estado": "SP",
    "ehPrincipal": true,
    "dataCriacao": "2026-04-14T16:50:15Z"
  },
  {
    "id": "660e8400-e29b-41d4-a716-446655440001",
    "tipo": 3,
    "logradouro": "Rua Augusta",
    "numero": "500",
    "cidade": "São Paulo",
    "estado": "SP",
    "ehPrincipal": false,
    "dataCriacao": "2026-04-14T16:50:30Z"
  }
]
```

### Cenário 3: Deletar Cliente (Cascade)
```
DELETE /api/clientes/{clienteId}

Banco:
- Clientes.Ativo: 1 → 0
- Enderecos.Ativo: 1 → 0 (para todos com mesmo ClienteId)

Comportamento:
✅ Dados nunca são removidos
✅ QueryFilters filtram automaticamente
✅ Histórico de auditoria preservado
✅ Se necessário, pode reativar cliente e endereços
```

---

## 📈 Evolução da Arquitetura

```
PASSO 16-17: Single Address per Client
┌──────────────┐
│ Cliente      │
├──────────────┤
│ Cep          │ ← Um único CEP
│ Logradouro   │
│ Bairro       │
│ Cidade       │
│ Estado       │
└──────────────┘

PASSO 18+: Multiple Addresses per Client
┌──────────────┐          ┌──────────────┐
│ Cliente      │  1:N     │ Endereco     │
├──────────────┤──────────├──────────────┤
│ ✨ Ativo     │          │ Tipo         │
│ ✨ Data*     │          │ Cep          │
│ Collection   │          │ Logradouro   │
│ Enderecos    │          │ ✨ Ativo     │
└──────────────┘          │ ✨ Data*     │
                          └──────────────┘

PASSO 28+: Database Synchronized
✅ C# Models ↔ SQL Tables (100% sincronizado)
✅ Migrations aplicadas e rastreadas
✅ Soft Delete pattern implementado
✅ Query Filters otimizados com índices
✅ Auditoria completa (DataCriacao/Atualização)
✅ Cascade Delete para integridade referencial
```

---

## 🎓 Resumo de Aprendizado

| Tópico | Antes (PASSO 17) | Depois (PASSO 28) |
|--------|-------------------|------------------|
| **Endereços por Cliente** | 1 (único) | N (múltiplos) |
| **Tipos de Endereço** | ❌ Não existe | ✅ TipoEndereco enum |
| **Soft Delete** | ❌ Hard delete | ✅ Ativo flag |
| **Auditoria** | ❌ Nenhuma | ✅ DataCriacao/Atualização |
| **Banco Sincronizado** | ⚠️ Manual | ✅ Migrations automáticas |
| **Performance** | ❌ Sem índices | ✅ 4 índices otimizados |
| **Integridade** | ⚠️ Manual | ✅ FK com Cascade |
| **Query Filters** | ❌ Nenhum | ✅ Soft delete automático |

---

**Criado em:** 14/04/2026  
**Versão:** PASSO 28  
**Status:** ✅ Documentado e Pronto
