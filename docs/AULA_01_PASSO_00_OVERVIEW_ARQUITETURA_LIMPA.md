# 🎯 AULA 01 - PASSO 00: Overview da Arquitetura Limpa & Setup Inicial

## 👨‍🏫 Instrutor e Contexto

**Prof. Eng. Cristiano de Paula**

> Desenvolvedor desde 1999 | Especialista em Back-End, Sistemas Embarcados e Automação IoT<br />
><br />
> 🎓 Mestrando em Engenharia Elétrica (UFSCar)<br />
> 🎓 Bacharel em Engenharia Elétrica (UAM)<br />
> 🎓 Especialização em IA Generativa e Tecnologias Imersivas (UFG)<br />
> 🎓 Pós-Graduação em Gestão e Governança de TI (UNIP)<br />
> 🎓 Tecnólogo em Análise e Desenvolvimento de Sistemas (UNIP)<br />

---

## 🎯 Objetivo

Construir a **fundação do Microsserviço de Usuários** do Projeto Nexus Ecommerce. Este módulo não é um exercício acadêmico; é a **simulação exata de um ambiente corporativo de produção**, elevando o código de "funcional" para "nível sênior".

Ao final desta AULA 01, você terá:

 ✅ Uma estrutura de projeto seguindo **Clean Architecture** <br />
 ✅ Conhecimento de **Microsserviços** e sua divisão de responsabilidades<br />
 ✅ Implementação de **Value Objects** e **Entidades de Domínio**<br />
 ✅ Padrões de **Separação de Camadas** (Domain, Application, Infrastructure, API)<br />
 ✅ Integração com **Entity Framework Core 10**<br />
 ✅ Configuração de **JWT** para segurança<br />
 ✅ Um banco de dados estruturado e versionado via **Migrations**<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ Microsserviços

```text
ANTES (Monolito):
┌─────────────────────────────────────┐
│   APLICAÇÃO ÚNICA GIGANTE           │
├─────────────────────────────────────┤
│ Usuários | Catálogo | Pedidos       │
│ Pagamento | Entrega | Avaliações    │
│ Autenticação | Notificação          │
└─────────────────────────────────────┘
     ❌ Muito acoplada
     ❌ Difícil de escalar
     ❌ Um erro traz tudo abaixo

DEPOIS (Microsserviços):
┌──────────────────────────────────────────────────────────────┐
│              API Gateway (Central Routing)                   │
└──────────────────────────────────────────────────────────────┘
        │                    │                    │
        ▼                    ▼                    ▼
    ┌────────┐           ┌────────┐          ┌────────┐
    │Serviço │           │Serviço │          │Serviço │
    │Usuários│           │Catálogo│          │Pedidos │
    │   :5001│           │  :5002 │          │ :5003  │
    │BD User │           │BD Cat  │          │BD Ped  │
    └────────┘           └────────┘          └────────┘
    
    ✅ Baixo acoplamento
    ✅ Escalável independentemente
    ✅ Um serviço cai, outros continuam
    ✅ Times podem evoluir separadamente
```

**Neste curso, focaremos no Microsserviço de Usuários.**

---

### 2️⃣ Clean Architecture (Arquitetura Limpa)

Criada por **Robert C. Martin (Uncle Bob)**, ela estabelece uma **Regra de Ouro:**

```text
╔═══════════════════════════════════════════╗
║  CAMADAS DO SISTEMA (De dentro para fora) ║
╠═══════════════════════════════════════════╣
║  1️⃣ DOMAIN (Entidades)                    ║
║     - Regras de negócio puras             ║
║     - Sem dependências externas           ║
║     - Testável sem mocks complexos        ║
├───────────────────────────────────────────┤
║  2️⃣ APPLICATION (Casos de Uso)            ║
║     - Orquestra o fluxo                   ║
║     - Valida contra regras do domínio     ║
║     - Comunica com interfaces             ║
├───────────────────────────────────────────┤
║  3️⃣ INFRASTRUCTURE (Persistência)         ║
║     - Implementação das interfaces        ║
║     - Banco de dados, APIs externas       ║
║     - Detalhes técnicos                   ║
├───────────────────────────────────────────┤
║  4️⃣ API (Controladores HTTP)              ║
║     - Recebe requisições da web           ║
║     - Retorna JSON                        ║
║     - Gerencia sessões/tokens             ║
╚═══════════════════════════════════════════╝

🔑 REGRA DA DEPENDÊNCIA:
   Código interno NÃO depende de código externo!
   
   ✅ Correto:    Domain → Application → Infrastructure → API
   ❌ Errado:     API → Domain (cyclic!)
```

**Benefícios:**

- Testabilidade (testa regras de negócio sem banco de dados)
- Manutenibilidade (mudanças isoladas por camada)
- Reusabilidade (Domain reutilizável em CLI, Worker Job, etc)
- Escalabilidade (evita "God Classes")

---

### 3️⃣ Entity Framework Core (ORM - Object-Relational Mapping)

```text
SEU CÓDIGO C#:
public class Cliente
{
    public Guid Id { get; set; }
    public string Email { get; set; }
}

           ↓↓↓ EF Core faz a mágica ↓↓↓

TABELA SQL:
CREATE TABLE Clientes (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Email NVARCHAR(255) NOT NULL
);

Benefícios:
✅ Escrever menos SQL manualmente
✅ Type-safe queries (erros em compile-time)
✅ Migrations (versionamento do banco)
✅ Suporta múltiplos bancos (SQL Server, PostgreSQL, SQLite)
```

---

### 4️⃣ Value Objects vs Entities

```text
VALUE OBJECT (Objeto de Valor):
┌─────────────────────────────┐
│ CPF: "123.456.789-00"       │
│ - Sem ID próprio            │
│ - Definido apenas pelo valor│
│ - Imutável                  │
│ - Comparação por valor      │
└─────────────────────────────┘

Dois CPFs com mesmo número = Identicamente iguais
cpf1 = new Cpf("12345678900")
cpf2 = new Cpf("12345678900")
cpf1 == cpf2 // TRUE (mesmo valor!)


ENTITY (Entidade):
┌──────────────────────────────┐
│ Cliente ID: "abc-123"        │
│ Nome: "João"                 │
│ CPF: "123.456.789-00"        │
│ - TEM ID próprio (identidade)│
│ - Mutável (pode mudar estado)│
│ - Comparação por ID          │
└──────────────────────────────┘

Dois clientes diferentes mesmo com mesmo nome/CPF
cliente1.Id = "abc-123"
cliente2.Id = "xyz-789"
cliente1 != cliente2 // TRUE (IDs diferentes!)
```

---

### 5️⃣ JWT (JSON Web Token)

```text
FLUXO TRADICIONAL (com sessão):

Cliente              Servidor
  │────Login────────→│
  │                  │├─ Cria sessão em memória
  │←────SessionID────│ Armazena em Redis/RAM
  │                  │
  │──GET /perfil────→│
  │(SessionID)       │├─ Busca sessão em memória
  │←────HTML/JSON────│

❌ Problema: Servidor precisa lembrar de TODAS as sessões!


FLUXO JWT (Stateless):

Cliente              Servidor
  │────Login────────→│
  │                  │├─ Cria JWT
  │←────JWT TOKEN────│ Token = Header.Payload.Signature
  │                  │ Exemplo: eyJhbGc...
  │                  │
  │──GET /perfil────→│
  │(Authorization: Bearer JWT)│
  │                  │├─ Valida assinatura (sem DB!)
  │←────HTML/JSON────│ Se válido, extrai dados do payload

✅ Vantagem: Servidor é stateless! Não precisa RAM
✅ Escalável: Pode ter 1000 servidores
✅ Seguro: Token assinado com chave privada
```

---

## 🏗️ Estrutura de Projetos

```text
NexusEcommerce.Usuario/
│
├── 📁 src/
│   ├── NexusEcommerce.Usuario.Domain/           ← Camada 1: Regras de Negócio
│   │   ├── Entities/
│   │   │   └── Cliente.cs
│   │   ├── ValueObjects/
│   │   │   └── Cpf.cs
│   │   └── Exceptions/
│   │       └── DomainException.cs
│   │
│   ├── NexusEcommerce.Usuario.Application/      ← Camada 2: Orquestração
│   │   ├── Interfaces/
│   │   │   ├── IClienteService.cs
│   │   │   └── IConsultaCepService.cs
│   │   ├── Services/
│   │   │   └── ClienteService.cs
│   │   └── DTOs/
│   │       └── ClienteDtos.cs
│   │
│   ├── NexusEcommerce.Usuario.Infrastructure/   ← Camada 3: Persistência
│   │   ├── Data/
│   │   │   ├── ApplicationDbContext.cs
│   │   │   ├── Configurations/
│   │   │   │   └── ClienteConfiguration.cs
│   │   │   └── Migrations/
│   │   ├── ExternalServices/
│   │   │   └── ViaCepService.cs
│   │   └── Repositories/
│   │       └── ClienteRepository.cs
│   │
│   └── NexusEcommerce.Usuario.API/              ← Camada 4: Interface HTTP
│       ├── Controllers/
│       │   └── ClientesController.cs
│       ├── Filters/
│       │   └── GlobalValidationFilter.cs
│       ├── Middlewares/
│       │   └── ExceptionMiddleware.cs
│       └── Program.cs
│
├── 📁 tests/
│   ├── NexusEcommerce.Usuario.Tests.Unit/
│   ├── NexusEcommerce.Usuario.Tests.Integration/
│   └── NexusEcommerce.Usuario.Tests.API/
│
├── 📁 benchmarks/
│   └── NexusEcommerce.Usuario.Benchmarks/
│
└── NexusEcommerce.Usuario.sln
```

---

## 🔍 Detalhes: Script de Setup Automatizado

### Pré-Requisitos

```powershell
# 1. Verificar versão do .NET
dotnet --version
# Esperado: 10.0.x ou superior

# 2. SQL Server (Docker recomendado)
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=SenhaForte@123" `
  -p 1433:1433 `
  --name mssql-server `
  mcr.microsoft.com/mssql/server:2022-latest

# 3. Ferramenta EF CLI
dotnet tool install --global dotnet-ef --version 10.0.*
```

### 1️⃣ Script de Criação (Executar no PowerShell)

```powershell
# ═══════════════════════════════════════════════════════════════
# Script: Criar Solução Nexus Ecommerce - Microsserviço Usuários
# Autor: Prof. Cristiano de Paula
# Data: 2025
# ═══════════════════════════════════════════════════════════════

# 📁 ETAPA 1: Preparar Estrutura de Diretórios
Write-Host "📁 Criando estrutura de diretórios..." -ForegroundColor Cyan
New-Item -ItemType Directory -Path src, tests, benchmarks -Force | Out-Null

# 📦 ETAPA 2: Criar Solução e Projetos
Write-Host "📦 Criando solução e projetos..." -ForegroundColor Cyan

dotnet new sln -n NexusEcommerce.Usuario -f

# Camada 1: Domain (regras de negócio puras)
dotnet new classlib -n NexusEcommerce.Usuario.Domain `
  -o src/NexusEcommerce.Usuario.Domain -f net10.0

# Camada 2: Application (casos de uso)
dotnet new classlib -n NexusEcommerce.Usuario.Application `
  -o src/NexusEcommerce.Usuario.Application -f net10.0

# Camada 3: Infrastructure (persistência e APIs externas)
dotnet new classlib -n NexusEcommerce.Usuario.Infrastructure `
  -o src/NexusEcommerce.Usuario.Infrastructure -f net10.0

# Camada 4: API (controladores HTTP)
dotnet new webapi -n NexusEcommerce.Usuario.API `
  -o src/NexusEcommerce.Usuario.API -f net10.0

# 🔗 ETAPA 3: Adicionar Projetos à Solução
Write-Host "🔗 Adicionando projetos à solução..." -ForegroundColor Cyan
Get-ChildItem -Path . -Filter *.csproj -Recurse | ForEach-Object { 
    dotnet sln add $_.FullName 
}

# 📚 ETAPA 4: Definir Referências (Clean Architecture)
Write-Host "📚 Configurando referências entre camadas..." -ForegroundColor Yellow

# Application depende de Domain
dotnet add src/NexusEcommerce.Usuario.Application `
  reference src/NexusEcommerce.Usuario.Domain

# Infrastructure depende de Application e Domain
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  reference src/NexusEcommerce.Usuario.Application

dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  reference src/NexusEcommerce.Usuario.Domain

# API depende de Infrastructure e Application
dotnet add src/NexusEcommerce.Usuario.API `
  reference src/NexusEcommerce.Usuario.Infrastructure

dotnet add src/NexusEcommerce.Usuario.API `
  reference src/NexusEcommerce.Usuario.Application

# 📦 ETAPA 5: Instalar Pacotes NuGet (Versionados para .NET 10)
Write-Host "📦 Instalando pacotes NuGet..." -ForegroundColor Green

# === Infrastructure ===
Write-Host "  → Instalando em Infrastructure..." -ForegroundColor Gray
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.EntityFrameworkCore.SqlServer -v 10.0.*

dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.EntityFrameworkCore.Relational -v 10.0.*

dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.AspNetCore.Identity.EntityFrameworkCore -v 10.0.*

dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Mapster -v 7.0.*

dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.Extensions.Http.Polly -v 10.0.*

# === API ===
Write-Host "  → Instalando em API..." -ForegroundColor Gray
dotnet add src/NexusEcommerce.Usuario.API `
  package Microsoft.AspNetCore.Authentication.JwtBearer -v 10.0.*

dotnet add src/NexusEcommerce.Usuario.API `
  package Microsoft.AspNetCore.Authorization -v 10.0.*

dotnet add src/NexusEcommerce.Usuario.API `
  package Scalar.AspNetCore -v 1.0.*

dotnet add src/NexusEcommerce.Usuario.API `
  package Mapster.DependencyInjection -v 1.0.*

dotnet add src/NexusEcommerce.Usuario.API `
  package Microsoft.EntityFrameworkCore.Design -v 10.0.*

# === Testes ===
Write-Host "  → Criando projetos de teste..." -ForegroundColor Gray
dotnet new xunit -n NexusEcommerce.Usuario.Tests.Unit `
  -o tests/NexusEcommerce.Usuario.Tests.Unit -f net10.0

dotnet new xunit -n NexusEcommerce.Usuario.Tests.Integration `
  -o tests/NexusEcommerce.Usuario.Tests.Integration -f net10.0

# Referências dos testes
dotnet add tests/NexusEcommerce.Usuario.Tests.Unit `
  reference src/NexusEcommerce.Usuario.Domain

dotnet add tests/NexusEcommerce.Usuario.Tests.Integration `
  reference src/NexusEcommerce.Usuario.Infrastructure

dotnet add tests/NexusEcommerce.Usuario.Tests.Integration `
  reference src/NexusEcommerce.Usuario.API

# 🛠️ ETAPA 6: Configurar Entity Framework CLI
Write-Host "🛠️ Configurando ferramenta Entity Framework..." -ForegroundColor Magenta
dotnet tool uninstall --global dotnet-ef | Out-Null
dotnet tool install --global dotnet-ef --version 10.0.* | Out-Null

# ✅ ETAPA 7: Compilação Inicial
Write-Host "✅ Compilando solução..." -ForegroundColor Cyan
dotnet build

Write-Host "`n✨ SETUP COMPLETO! ✨" -ForegroundColor Green
Write-Host "Próximo passo: Defina a connection string em appsettings.json" -ForegroundColor Yellow
```

### 2️⃣ Configurar Connection String

📄 **`src/NexusEcommerce.Usuario.API/appsettings.json`**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=NexusEcommerce_Usuarios;User Id=sa;Password=SenhaForte@123;Encrypt=false;TrustServerCertificate=true;"
  },
  "Jwt": {
    "SecretKey": "sua-chave-secreta-super-longa-minimo-32-caracteres-!!!",
    "Issuer": "NexusEcommerce.Usuario",
    "Audience": "NexusEcommerce.Client",
    "ExpiryMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

---

## ✅ Resultado Esperado

### Após executar o script

```text
📁 Estrutura criada
✅ 4 camadas de código (Domain, Application, Infrastructure, API)
✅ Projetos de testes (Unit, Integration)
✅ Pacotes NuGet instalados
✅ Solução compila sem erros
✅ Banco de dados vazio (pronto para migrations)
```

### Verificação

```powershell
# 1. Verificar estrutura
ls -R src/ tests/

# 2. Compilar
dotnet build

# 3. Verificar pacotes instalados
cd src/NexusEcommerce.Usuario.Infrastructure
dotnet list package
```

---

## 🧪 Testes do Setup

### 1️⃣ Verificar que a Solução Compila

```powershell
dotnet build
# Esperado: "Build succeeded"
```

### 2️⃣ Verificar Referências

```powershell
dotnet sln list
# Esperado: 4 camadas + testes listadas
```

### 3️⃣ Testar Conexão com Banco

```powershell
# Criar primeira migration
dotnet ef migrations add InitialCreate `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Aplicar migration
dotnet ef database update `
  -s src/NexusEcommerce.Usuario.API `
  -p src/NexusEcommerce.Usuario.Infrastructure

# Verificar no SQL
SELECT * FROM AspNetUsers;  -- Tabela do Identity
```

---

## 📋 Checklist de Implementação

- ✅ Script PowerShell executado sem erros
- ✅ 4 camadas criadas (Domain, Application, Infrastructure, API)
- ✅ Referências entre camadas configuradas
- ✅ Pacotes NuGet instalados (versão 10.0.*)
- ✅ Connection string configurada
- ✅ JWT configurado em appsettings.json
- ✅ Solução compila sem erros
- ✅ Entity Framework CLI instalado
- ✅ Primeira migration criada
- ✅ Banco de dados sincronizado

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 01: Camada Domain - Exceções e Value Objects**

- Criar `DomainException` (tratamento de erros de negócio)
- Implementar `Cpf` como Value Object
- Implementar `Email` como Value Object
- Testes unitários para validações

**AULA 01 - PASSO 02: Entidade Principal**

- Criar entidade `Cliente` com protección de estado
- Mapear para banco de dados
- Implementar lógica de negócio

**AULA 01 - PASSO 03: Camada Application**

- Criar interfaces (IClienteService)
- Implementar DTOs
- Orquestração de fluxos

**AULA 01 - PASSO 04: Camada Infrastructure**

- DbContext com IdentityDbContext
- Configurations com Fluent API
- Repositories

**AULA 01 - PASSO 05: Camada API**

- Controllers HTTP
- JWT Authentication
- Filters e Middlewares

---

## 📊 Resumo da AULA 01

```text
CONCEITOS:
├─ Microsserviços
├─ Clean Architecture
├─ Entity Framework Core
├─ Value Objects vs Entities
└─ JWT (JSON Web Tokens)

CAMADAS:
├─ 1️⃣ Domain (Regras de Negócio)
├─ 2️⃣ Application (Orquestração)
├─ 3️⃣ Infrastructure (Persistência)
└─ 4️⃣ API (HTTP/Controllers)

OBJETIVO:
└─ Fundação sólida para microsserviço de usuários

PRÓXIMO:
└─ Implementar cada camada passo-a-passo
```

---

## 💡 Dicas Profissionais

1. **Nunca quebre a Regra da Dependência:**
   ```csharp
   // ❌ NUNCA FAÇA ISSO:
   public class Cliente
   {
       private readonly IHttpClientFactory _http;  // Domain conhecendo HTTP!
   }
   
   // ✅ SEMPRE FAÇA ASSIM:
   public class Cliente
   {
       public Cpf Cpf { get; private set; }  // Apenas lógica
   }
   ```

2. **DTOs protegem seu domínio:**
   ```csharp
   // ❌ Perigoso: Cliente exposto na web
   [HttpPost]
   public void Criar(Cliente cliente) { }
   
   // ✅ Seguro: DTO aceita apenas o necessário
   [HttpPost]
   public void Criar(CriarClienteRequest dto) { }
   ```

3. **Entity Framework: Lazy vs Eager Loading:**
   ```csharp
   // ❌ N+1 Query Problem
   var clientes = await _context.Clientes.ToListAsync();
   foreach (var c in clientes)
       var pedidos = await _context.Pedidos.Where(p => p.ClienteId == c.Id).ToListAsync();
   
   // ✅ Eager Loading com Include
   var clientes = await _context.Clientes
       .Include(c => c.Pedidos)
       .ToListAsync();
   ```

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 00 | Status: ✅ PRONTO PARA COMEÇAR

**🚀 VAMOS COMEÇAR A BUILDEAR UM MICROSSERVIÇO DE PRODUÇÃO!**
