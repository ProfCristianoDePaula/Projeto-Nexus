# 🏗️ Arquitetura - PASSO 16 e PASSO 17

## 📐 Diagrama de Camadas

```
┌─────────────────────────────────────────────────────────────────┐
│                        FRONTEND (React)                         │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │ ETAPA 1: Registrar         ETAPA 2: Validar CEP        │   │
│  │ /api/auth/registrar        /api/clientes/validar-cep   │   │
│  │                                                         │   │
│  │ ETAPA 3: Completar Perfil  (baseado em resultado)     │   │
│  │ /api/clientes/completar-perfil                         │   │
│  │ - Se PrecisaDadosManual=false: poucos campos           │   │
│  │ - Se PrecisaDadosManual=true: todos os campos          │   │
│  └─────────────────────────────────────────────────────────┘   │
│                              ↓                                  │
│                        HTTP Requests                            │
└────────────────────────────┬──────────────────────────────────┘
                             │
                             ↓
┌─────────────────────────────────────────────────────────────────┐
│               BACKEND - ASP.NET Core 10 / C# 14               │
├─────────────────────────────────────────────────────────────────┤
│                                                                │
│  API LAYER (Controllers)                                      │
│  ─────────────────────────                                    │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │ ClientesController                                      │ │
│  │ • ValidarCep()        [PASSO 16]                       │ │
│  │ • CompletarPerfil()   [PASSO 17]                       │ │
│  │                                                         │ │
│  │ Responsabilidades:                                      │ │
│  │ • Validar formato CEP (8 dígitos)                      │ │
│  │ • Extrair identityId do JWT                           │ │
│  │ • Fast-Fail validation                                 │ │
│  │ • Orquestrar chamadas ao service                       │ │
│  │ • Tratamento de exceções HTTP                          │ │
│  └──────────────────────┬─────────────────────────────────┘ │
│                         │                                     │
│                         ↓                                     │
│  APPLICATION LAYER (Interfaces & Services)                   │
│  ─────────────────────────────────────────                   │
│  ┌──────────────────────────────────────────────────────┐   │
│  │ IConsultaCepService (interface)                      │   │
│  │ └─ ViaCepService (implementação)                     │   │
│  │    • BuscarEnderecoPorCepAsync()                     │   │
│  │    • Consulta ViaCEP API (timeout 5s)               │   │
│  │    • Desserializa JSON (ViaCepResponse)             │   │
│  │    • Retorna EnderecoDto ou null                     │   │
│  │    • Fallback seguro (nunca lança exceção)          │   │
│  └──────────────┬────────────────────────────────────┘   │
│                 │                                         │
│                 │ (HTTP - ViaCEP)                        │
│                 ↓                                         │
│           ┌─────────────────────────────┐               │
│           │ ViaCEP API (externa)        │               │
│           │ https://viacep.com.br/ws/   │               │
│           │ {cep}/json/                 │               │
│           │                             │               │
│           │ Resposta: { "cep", "erro",  │               │
│           │            "logradouro",    │               │
│           │            "bairro", ... }  │               │
│           └─────────────────────────────┘               │
│                 ↑                                         │
│                 │                                         │
│  ┌──────────────┴────────────────────────────────────┐   │
│  │ IClienteService (interface)                       │   │
│  │ └─ ClienteService (implementação)                │   │
│  │    • CriarClienteAsync()                         │   │
│  │    • Recebe dados completos + validados          │   │
│  │    • Cria entidade Cliente no domínio            │   │
│  │    • Persiste no BD                              │   │
│  │    • Retorna ClienteResponseDto                  │   │
│  └──────────────┬─────────────────────────────────┘   │
│                 │                                       │
│                 ↓                                       │
│  DOMAIN LAYER (Entidades & Lógica de Negócio)        │
│  ──────────────────────────────────────────           │
│  ┌──────────────────────────────────────┐            │
│  │ Entity: Cliente                      │            │
│  │ • Id, IdentityId, NomeCompleto       │            │
│  │ • Cpf (ValueObject)                  │            │
│  │ • Email, Role                        │            │
│  │ • Cep, Logradouro, Bairro            │            │
│  │ • Cidade, Estado, NumeroEndereco     │            │
│  │                                      │            │
│  │ Método: AtribuirEndereco()           │            │
│  │ • Valida CEP (não vazio, 8+ chars)  │            │
│  │ • Atribui endereço completo          │            │
│  │ • Garante estado válido              │            │
│  └──────────────┬──────────────────────┘            │
│                 │                                    │
│                 ↓                                    │
│  PERSISTENCE LAYER (Entity Framework)               │
│  ────────────────────────────────────               │
│  ┌──────────────────────────────────┐              │
│  │ ApplicationDbContext              │              │
│  │ • DbSet<Cliente> Clientes        │              │
│  │ • SaveChangesAsync()             │              │
│  │                                  │              │
│  │ Migrations:                      │              │
│  │ • Tabela: Clientes               │              │
│  │ • Índice único: IX_Clientes_Cpf │              │
│  └──────────────┬──────────────────┘              │
│                 │                                  │
│                 ↓                                  │
│  DATA LAYER (SQL Server)                         │
│  ────────────────────────                        │
│  ┌──────────────────────────────┐               │
│  │ Database: NexusEcommerce     │               │
│  │                              │               │
│  │ Table: Clientes              │               │
│  │ • Id (GUID, PK)              │               │
│  │ • IdentityId (nvarchar)      │               │
│  │ • NomeCompleto (nvarchar)    │               │
│  │ • Cpf (nvarchar, UNIQUE)     │               │
│  │ • Email (nvarchar)           │               │
│  │ • Cep (nvarchar)             │               │
│  │ • Logradouro (nvarchar)      │               │
│  │ • Bairro (nvarchar)          │               │
│  │ • Cidade (nvarchar)          │               │
│  │ • Estado (nvarchar)          │               │
│  │ • NumeroEndereco (nvarchar)  │               │
│  │ • Role (int)                 │               │
│  └──────────────────────────────┘               │
│                                                │
└───────────────────────────────────────────────┘
```

---

## 🔄 Fluxo de Dados - PASSO 16

```
Frontend: POST /api/clientes/validar-cep
Body: { "cep": "01310100" }
         │
         ↓
ClientesController.ValidarCep()
  ├─ Valida: 8 dígitos? ✅
  ├─ Chama: cepService.BuscarEnderecoPorCepAsync("01310100")
  │   │
  │   └─ ViaCepService.BuscarEnderecoPorCepAsync()
  │       ├─ HttpClient.GetFromJsonAsync() [Timeout 5s]
  │       ├─ ViaCEP API retorna: { "logradouro", "bairro", ... }
  │       ├─ Desserializa em ViaCepResponse
  │       └─ Retorna: EnderecoDto("Avenida Paulista", "Bela Vista", ...)
  │
  ├─ Verifica: Logradouro vazio?
  │   ├─ Não → PrecisaDadosManual = false
  │   └─ Sim → PrecisaDadosManual = true
  │
  └─ Retorna: 200 OK
     ValidarCepResponseDto {
       valido: true,
       cep: "01310100",
       logradouro: "Avenida Paulista",
       bairro: "Bela Vista",
       localidade: "São Paulo",
       uf: "SP",
       precisaDadosManual: false,
       mensagem: null
     }
         │
         ↓
Frontend: Recebe resposta
  ├─ Se precisaDadosManual = false
  │   └─ Mostra: Nome, CPF, CEP, Número (Rua/Bairro pré-preenchidas)
  │
  └─ Se precisaDadosManual = true
      └─ Mostra: Nome, CPF, CEP, Número, RUA, BAIRRO, CIDADE, UF
```

---

## ⚡ Fluxo de Dados - PASSO 17

```
Frontend: POST /api/clientes/completar-perfil
Body: {
  "nomeCompleto": "João Silva",
  "cpf": "12345678900",
  "cep": "01310100",
  "numeroEndereco": "100",
  "logradouro": null,      ← Se CEP foi completo
  "bairro": null,
  "localidade": null,
  "uf": null
}
Header: Authorization: Bearer <JWT>
         │
         ↓
ClientesController.CompletarPerfil()
  ├─ Valida: ModelState? ✅
  ├─ Extrai: identityId do JWT (nunca do JSON!)
  ├─ Valida: CEP tem 8 dígitos? ✅
  │
  ├─ Consulta ViaCEP internamente
  │   └─ cepService.BuscarEnderecoPorCepAsync("01310100")
  │       └─ Retorna: EnderecoDto com dados completos
  │
  ├─ Determina: PrecisaDadosManual?
  │   ├─ Logradouro vazio? NÃO
  │   └─ PrecisaDadosManual = false
  │
  ├─ FAST-FAIL CHECK
  │   ├─ Se PrecisaDadosManual = true
  │   │   ├─ Valida: Logradouro preenchido? ✅
  │   │   ├─ Valida: Bairro preenchido? ✅
  │   │   ├─ Valida: Localidade preenchida? ✅
  │   │   ├─ Valida: UF preenchido? ✅
  │   │   │
  │   │   ├─ Se ALGUM vazio → 400 Bad Request AQUI (fast-fail)
  │   │   │   "CEP incompleto... Informe: rua, bairro, cidade, UF"
  │   │   │
  │   │   └─ Se TODOS OK
  │   │       └─ Usa dados manuais do CompletarPerfilInputModel
  │   │
  │   └─ Se PrecisaDadosManual = false
  │       └─ Ignora dados manuais, usa ViaCEP
  │
  ├─ Monta: CompletarPerfilDto com dados mesclados
  │   {
  │     nomeCompleto: "João Silva",
  │     cpf: "12345678900",
  │     cep: "01310100",
  │     numeroEndereco: "100",
  │     logradouro: "Avenida Paulista" (ViaCEP),
  │     bairro: "Bela Vista" (ViaCEP),
  │     localidade: "São Paulo" (ViaCEP),
  │     uf: "SP" (ViaCEP)
  │   }
  │
  ├─ Chama: IClienteService.CriarClienteAsync()
  │   │
  │   └─ ClienteService.CriarClienteAsync()
  │       ├─ Cria: new Cliente(identityId, dto.NomeCompleto, dto.Cpf, email)
  │       ├─ Atribui: cliente.AtribuirEndereco(
  │       │     dto.Cep,
  │       │     dto.Logradouro ?? "",
  │       │     dto.Bairro ?? "",
  │       │     dto.Localidade ?? "",
  │       │     dto.Uf ?? "",
  │       │     dto.NumeroEndereco
  │       │   )
  │       ├─ Context: context.Clientes.Add(cliente)
  │       ├─ Salva: await context.SaveChangesAsync()
  │       │   │
  │       │   └─ INSERT Cliente INTO [Clientes]
  │       │       VALUES (Id, IdentityId, NomeCompleto, Cpf, Email,
  │       │               Cep, Logradouro, Bairro, Cidade, Estado, Numero, Role)
  │       │
  │       └─ Retorna: cliente.Adapt<ClienteResponseDto>()
  │           {
  │             id: "550e8400-...",
  │             nomeCompleto: "João Silva",
  │             email: "joao@example.com",
  │             cpfFormatado: "123.456.789-00",
  │             role: "Cliente"
  │           }
  │
  └─ Retorna: 200 OK
     {
       "mensagem": "Perfil completado com sucesso!",
       "dados": { ... }
     }
         │
         ↓
Frontend: Recebe resposta
  └─ Redireciona para Dashboard ✅
```

---

## 🛡️ Validação em Camadas

```
┌─────────────────────────────────────────────┐
│ VALIDAÇÃO NA API (Controller)               │
├─────────────────────────────────────────────┤
│ • ModelState (DataAnnotations)              │
│ • CEP: exatos 8 dígitos                    │
│ • Fast-Fail: Dados manuais obrigatórios    │
└────────────┬────────────────────────────────┘
             │ (passa → próxima camada)
             ↓
┌─────────────────────────────────────────────┐
│ VALIDAÇÃO NA APLICAÇÃO (Service)            │
├─────────────────────────────────────────────┤
│ • Conversão de tipos                        │
│ • Lógica de negócio                         │
│ • Orquestração de serviços                  │
└────────────┬────────────────────────────────┘
             │ (passa → próxima camada)
             ↓
┌─────────────────────────────────────────────┐
│ VALIDAÇÃO NO DOMÍNIO (Entity)               │
├─────────────────────────────────────────────┤
│ • Construtor: valida estado inicial         │
│ • AtribuirEndereco(): valida CEP, email     │
│ • ValueObjects: Cpf valida CPF              │
│ • Exceções: DomainException                 │
└────────────┬────────────────────────────────┘
             │ (passa → próxima camada)
             ↓
┌─────────────────────────────────────────────┐
│ VALIDAÇÃO NO BANCO (Constraints)            │
├─────────────────────────────────────────────┤
│ • NOT NULL constraints                      │
│ • UNIQUE constraints (CPF)                  │
│ • Foreign Key constraints                   │
│ • DbUpdateException                         │
└─────────────────────────────────────────────┘
```

---

## 📊 Fluxo de Decisão - Dados Manuais

```
                  ┌─ VALIDAR CEP ─┐
                  │ ViaCEP API     │
                  └────────┬────────┘
                           │
                ┌──────────┴──────────┐
                ↓                     ↓
         Retorna Dados          Sem Dados
         (ViaCEP OK)            (Erro/Timeout)
                │                     │
         ┌──────┴────────┐    ┌──────┴────────┐
         ↓               ↓    │               │
    Tem Rua/Bairro? Não?  Retorna null
    (Logradouro)         (Trata como erro)
         │                    │
    ┌────┴────┐              │
    ↓         ↓              │
   SIM       NÃO    ┌────────┴──────┐
    │         │     ↓               │
    │         └─► PrecisaDados    Retorna:
    │            Manual = true     valido=false
    │            (Pede ao user)    precisaDados=true
    │                              (Pede ao user)
    │                              │
    └─────────────┬────────────────┘
            PrecisaDados
            Manual = true
                │
                ↓
    FRONTEND PEDE DADOS MANUAIS
    • Rua
    • Bairro
    • Cidade
    • UF
                │
                ↓
    POST /api/clientes/completar-perfil
    com dados manuais preenchidos
                │
        ┌───────┴───────┐
        ↓               ↓
    Validação      Todos preenchidos?
    FAST-FAIL
        │               │
    NÃO│               ├─► SIM
       │               │
       │       ┌───────┴────────┐
    400 Bad    ↓                ↓
    Request    │            USE DADOS
    "Informe   │            MANUAIS
    rua,       │
    bairro,    ├─────────────┬─────────────┐
    cidade,    │             │             │
    UF"        │        Criar Cliente     │
               │             │             │
               │        ✅ 200 OK          │
               │                          │
               └──────────────┬───────────┘
                              │
                        SUCESSO! ✅
```

---

## 🔐 Segurança por Camada

```
┌──────────────────────────────────────────────────┐
│ API LAYER (ClientesController)                  │
├──────────────────────────────────────────────────┤
│ ✅ [Authorize] - JWT obrigatório                │
│ ✅ IdentityId extraído do Token (não JSON)      │
│ ✅ Validação de formato (CEP 8 dígitos)         │
│ ✅ Fast-Fail ANTES de chamar service            │
│ ✅ Nunca retorna 5xx em validação (200 OK)      │
│ ✅ Trata exceções específicas (400, 409, 500)   │
└──────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────┐
│ APPLICATION LAYER (Services)                    │
├──────────────────────────────────────────────────┤
│ ✅ Timeout em ViaCEP (5 segundos)               │
│ ✅ Fallback seguro (nunca lança exceção)        │
│ ✅ Desserialização JSON robusta                 │
│ ✅ Null checking em tudo                        │
│ ✅ Logging de erros (Debug.WriteLine)           │
└──────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────┐
│ DOMAIN LAYER (Entities)                         │
├──────────────────────────────────────────────────┤
│ ✅ Validação em construtor                      │
│ ✅ ValueObject Cpf com lógica própria           │
│ ✅ DomainException para erros de negócio        │
│ ✅ Métodos não-públicos para state changes      │
│ ✅ Rich Entity (estado sempre válido)           │
└──────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────┐
│ DATABASE LAYER (SQL)                            │
├──────────────────────────────────────────────────┤
│ ✅ Índice UNIQUE em CPF                         │
│ ✅ NOT NULL constraints                         │
│ ✅ Foreign Key constraints                      │
│ ✅ Parametrized queries (EF Core)               │
│ ✅ Connection string com autenticação           │
└──────────────────────────────────────────────────┘
```

---

## 📈 Performance

```
OPERAÇÃO                          TEMPO TÍPICO
─────────────────────────────────────────────
ValidarCep (ViaCEP API)           ~500ms
  └─ Timeout máximo: 5 segundos   (seguro)

CompletarPerfil (BD)              ~200ms
  └─ Sem I/O externo

Total (fluxo completo)            ~700ms
─────────────────────────────────────────────

OTIMIZAÇÕES IMPLEMENTADAS:
✅ Async/Await (não bloqueia thread)
✅ HttpClient com timeout (5s)
✅ Fast-Fail validation (menos processamento)
✅ Índices no BD (busca rápida de CPF)
✅ Connection pooling (reuso de conexões)
✅ Prepared statements (EF Core)
```

---

## 🎯 Princípios de Arquitetura

### 1. Clean Architecture
```
├─ Presentation (API Controllers)
├─ Application (Services, DTOs, Interfaces)
├─ Domain (Entities, ValueObjects, Exceptions)
└─ Infrastructure (Repositories, External Services)
```

### 2. SOLID Principles
- **S**ingle Responsibility: Cada classe tem 1 responsabilidade
- **O**pen/Closed: Extensível sem modificar código existente
- **L**iskov Substitution: Interfaces bem definidas
- **I**nterface Segregation: Interfaces específicas
- **D**ependency Inversion: Depende de abstrações (interfaces)

### 3. Domain-Driven Design
- **Entity**: Cliente com métodos de negócio
- **Value Object**: Cpf com validação própria
- **Service**: ViaCepService (orquestrador externo)
- **DTO**: Contrato de comunicação entre camadas
- **Exception**: DomainException para erros de negócio

### 4. Anti-Patterns Evitados
- ❌ Validação SQL-only (feita na API)
- ❌ Lógica de negócio no controller (feita no service)
- ❌ Acesso direto ao DbContext (vai por interface)
- ❌ Confiança em dados do frontend (sempre valida)
- ❌ Retorno de exceções (tratamento na API)

---

**Arquitetura Documentada Completa** ✅
