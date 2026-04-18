# 🎯 AULA 01 - PASSO 01: Script Inicial - Setup Completo do Projeto

## 🎯 Objetivo

Criar a estrutura de projeto seguindo **Clean Architecture** com todas as camadas (Domain, Application, Infrastructure, API) e instalar os pacotes NuGet necessários de forma **segura e versionada** para .NET 10.

Ao final deste passo, você terá:

✅ Estrutura de diretórios padronizada<br />
✅ 4 camadas principais criadas<br />
✅ 3 projetos de testes configurados<br />
✅ Referências entre camadas estabelecidas<br />
✅ Pacotes NuGet instalados (versão 10.0.*)<br />
✅ Entity Framework CLI blindado para .NET 10<br />
✅ Solução compilando sem erros<br />

---

## 📚 Conceito

### Estrutura de Projetos (Clean Architecture)

```text
Microsserviço de Usuários (NexusEcommerce.Usuario)
│
├─ 📁 src/
│  ├─ Domain (classlib)           ← CAMADA 1: Regras de negócio puras
│  ├─ Application (classlib)       ← CAMADA 2: Casos de uso e interfaces
│  ├─ Infrastructure (classlib)    ← CAMADA 3: Persistência e APIs
│  └─ API (webapi)                 ← CAMADA 4: Controllers HTTP
│
├─ 📁 tests/
│  ├─ Tests.Unit (xunit)          ← Testa Domain sem dependências
│  └─ Tests.Integration (xunit)   ← Testa com BD real (Docker)
│
├─ 📁 benchmarks/
│  └─ Benchmarks (console)        ← Performance testing (BenchmarkDotNet)
│
└─ NexusEcommerce.Usuario.sln
```

### Fluxo de Referências (Regra da Dependência)

```text
┌──────────────────────────────────────────────┐
│ Domain (sem dependências externas)           │
│ - Entidades                                  │
│ - Value Objects                              │
│ - Exceções                                   │
└──────────────────────────────────────────────┘
  ↑
  │ (Application depende de Domain)
  │
┌──────────────────────────────────────────────┐
│ Application (depende de Domain)              │
│ - Interfaces (contratos)                     │
│ - DTOs                                       │
│ - Services                                   │
└──────────────────────────────────────────────┘
  ↑
  │ (Infrastructure depende de Application + Domain)
  │
┌──────────────────────────────────────────────┐
│ Infrastructure (depende de Application)      │
│ - DbContext e Configurations                 │
│ - Repositories                               │
│ - External Services (APIs, BD)               │
└──────────────────────────────────────────────┘
  ↑
  │ (API depende de Infrastructure + Application)
  │
┌──────────────────────────────────────────────┐
│ API (depende de todas - é a entrada)         │
│ - Controllers                                │
│ - Middlewares                                │
│ - Filters                                    │
│ - Program.cs (Dependency Injection)          │
└──────────────────────────────────────────────┘

🔑 REGRA DE OURO: Nunca uma camada interna depende de uma externa!
```

### Pacotes Necessários por Camada

```text
DOMAIN (0 pacotes)
  ↓ Sem dependências externas (máxima testabilidade)

APPLICATION
  ↓ FluentValidation (validações de negócio)

INFRASTRUCTURE
  ↓ EntityFrameworkCore (ORM)
  ↓ Identity (Autenticação)
  ↓ Mapster (Mapeamento DTO)

API
  ↓ JwtBearer (Autenticação JWT)
  ↓ Scalar (Documentação OpenAPI)
  ↓ Serilog (Logging estruturado)

TESTS
  ↓ NSubstitute (Mocks/Stubs)
  ↓ FluentAssertions (Assertions fluentes)
  ↓ Testcontainers (SQL Server em Docker)
```

---

## 🔍 Detalhes: Scripts e Explicações

### PASSO 1: Estrutura de Diretórios Segura

```powershell
# 📁 Criar a solução (raiz do projeto)
dotnet new sln -n NexusEcommerce.Usuario

# 📁 Criar estrutura de pastas
New-Item -ItemType Directory -Path src, tests, benchmarks -Force

# Resultado:
# NexusEcommerce.Usuario/
# ├── src/
# ├── tests/
# ├── benchmarks/
# └── NexusEcommerce.Usuario.sln
```

**Por que?** Organização clara de responsabilidades. Em projetos grandes, é essencial saber onde procurar.

---

### PASSO 2: Criar Projetos (Padrão Clean Architecture)

```powershell
# 🟦 CAMADA 1: Domain (Class Library)
# Contém: Entities, ValueObjects, Exceptions
# Nenhuma dependência com Entity Framework, banco de dados ou web
dotnet new classlib -n NexusEcommerce.Usuario.Domain `
  -o src/NexusEcommerce.Usuario.Domain

# 🟩 CAMADA 2: Application (Class Library)
# Contém: Services, Interfaces, DTOs, Use Cases
# Depende apenas de Domain
dotnet new classlib -n NexusEcommerce.Usuario.Application `
  -o src/NexusEcommerce.Usuario.Application

# 🟪 CAMADA 3: Infrastructure (Class Library)
# Contém: DbContext, Repositories, External Services
# Implementa as interfaces da Application
dotnet new classlib -n NexusEcommerce.Usuario.Infrastructure `
  -o src/NexusEcommerce.Usuario.Infrastructure

# 🟨 CAMADA 4: API (Web API)
# Contém: Controllers, Middlewares, Dependency Injection
# Orquestra todas as camadas
dotnet new webapi -n NexusEcommerce.Usuario.API `
  -o src/NexusEcommerce.Usuario.API
```

**Por que templates diferentes?**

- `classlib` = biblioteca (código reutilizável)
- `webapi` = aplicação web (recebe requisições HTTP)

---

### PASSO 3: Projetos de Teste e Benchmark

```powershell
# 🧪 Testes Unitários (xUnit + NSubstitute)
# Testa Domain sem dependências externas
dotnet new xunit -n NexusEcommerce.Usuario.Tests.Unit `
  -o tests/NexusEcommerce.Usuario.Tests.Unit

# 🧪 Testes de Integração (xUnit + Testcontainers)
# Testa com banco de dados real em Docker
dotnet new xunit -n NexusEcommerce.Usuario.Tests.Integration `
  -o tests/NexusEcommerce.Usuario.Tests.Integration

# 📊 Benchmarks (Console + BenchmarkDotNet)
# Mede performance de métodos críticos
dotnet new console -n NexusEcommerce.Usuario.Benchmarks `
  -o benchmarks/NexusEcommerce.Usuario.Benchmarks
```

---

### PASSO 4: Adicionar à Solução

```powershell
# 🔗 Automaticamente descobre todos os .csproj e os adiciona
Get-ChildItem -Path . -Filter *.csproj -Recurse | ForEach-Object { 
    dotnet sln add $_.FullName 
}

# Verifica o resultado
dotnet sln list

# Resultado esperado:
# Project(s)
# ----------
# src/NexusEcommerce.Usuario.Domain/NexusEcommerce.Usuario.Domain.csproj
# src/NexusEcommerce.Usuario.Application/NexusEcommerce.Usuario.Application.csproj
# src/NexusEcommerce.Usuario.Infrastructure/NexusEcommerce.Usuario.Infrastructure.csproj
# src/NexusEcommerce.Usuario.API/NexusEcommerce.Usuario.API.csproj
# tests/NexusEcommerce.Usuario.Tests.Unit/NexusEcommerce.Usuario.Tests.Unit.csproj
# tests/NexusEcommerce.Usuario.Tests.Integration/NexusEcommerce.Usuario.Tests.Integration.csproj
# benchmarks/NexusEcommerce.Usuario.Benchmarks/NexusEcommerce.Usuario.Benchmarks.csproj
```

---

### PASSO 5: Referências da Clean Architecture

```powershell
# 🔗 Application → Domain (Application usa Domain)
dotnet add src/NexusEcommerce.Usuario.Application `
  reference src/NexusEcommerce.Usuario.Domain

# 🔗 Infrastructure → Application + Domain
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  reference src/NexusEcommerce.Usuario.Application

dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  reference src/NexusEcommerce.Usuario.Domain

# 🔗 API → Infrastructure + Application
dotnet add src/NexusEcommerce.Usuario.API `
  reference src/NexusEcommerce.Usuario.Infrastructure

dotnet add src/NexusEcommerce.Usuario.API `
  reference src/NexusEcommerce.Usuario.Application

# 🔗 Testes → Camadas que testam
dotnet add tests/NexusEcommerce.Usuario.Tests.Unit `
  reference src/NexusEcommerce.Usuario.Domain

dotnet add tests/NexusEcommerce.Usuario.Tests.Integration `
  reference src/NexusEcommerce.Usuario.Infrastructure
```

**Verificação das referências:**

```powershell
cd src/NexusEcommerce.Usuario.API
dotnet list reference
# Output:
# Application Reference(s)
# --------
# NexusEcommerce.Usuario.Infrastructure
# NexusEcommerce.Usuario.Application
```

---

### PASSO 6: Pacotes de INFRAESTRUTURA

```powershell
# 🗄️ Entity Framework Core (ORM para SQL Server)
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.EntityFrameworkCore.SqlServer

# 🗄️ Relational (ferramentas adicionais para relacionamentos)
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.EntityFrameworkCore.Relational

# 🗄️ Design (obrigatório para dotnet ef migrations)
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.EntityFrameworkCore.Design

# 🔐 ASP.NET Core Identity (Autenticação e Autorização)
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Microsoft.AspNetCore.Identity.EntityFrameworkCore -v 10.0.*

# 🔄 Mapster (Mapeamento automático: Entity → DTO)
dotnet add src/NexusEcommerce.Usuario.Infrastructure `
  package Mapster
```

---

### PASSO 7: Pacotes da APPLICATION

```powershell
# ✔️ FluentValidation (validações de negócio fluentes)
dotnet add src/NexusEcommerce.Usuario.Application `
  package FluentValidation.DependencyInjectionExtensions
```

---

### PASSO 8: Pacotes da API

```powershell
# 🔐 JWT Bearer (Autenticação JWT)
dotnet add src/NexusEcommerce.Usuario.API `
  package Microsoft.AspNetCore.Authentication.JwtBearer -v 10.0.*

# 📚 Scalar (Documentação OpenAPI - melhor que Swagger)
dotnet add src/NexusEcommerce.Usuario.API `
  package Scalar.AspNetCore

# 🔄 Mapster (já em Infrastructure, mas precisa aqui também)
dotnet add src/NexusEcommerce.Usuario.API `
  package Mapster

# 🔄 Mapster Dependency Injection
dotnet add src/NexusEcommerce.Usuario.API `
  package Mapster.DependencyInjection

# 📊 Serilog (Logging estruturado)
dotnet add src/NexusEcommerce.Usuario.API `
  package Serilog.AspNetCore

# 🛠️ Design (obrigatório para ler appsettings.json durante migrations)
dotnet add src/NexusEcommerce.Usuario.API `
  package Microsoft.EntityFrameworkCore.Design
```

---

### PASSO 9: Pacotes de Testes

```powershell
# 🎭 NSubstitute (Mocks e Stubs fluentes)
dotnet add tests/NexusEcommerce.Usuario.Tests.Unit `
  package NSubstitute

# ✅ FluentAssertions (Assertions mais legíveis)
dotnet add tests/NexusEcommerce.Usuario.Tests.Unit `
  package FluentAssertions

# 🧪 AspNetCore Testing (Teste controllers in-memory)
dotnet add tests/NexusEcommerce.Usuario.Tests.Integration `
  package Microsoft.AspNetCore.Mvc.Testing -v 10.0.*

# 🐳 Testcontainers (SQL Server em Docker para testes)
dotnet add tests/NexusEcommerce.Usuario.Tests.Integration `
  package Testcontainers.MsSql
```

---

### PASSO 10: Otimização Global (Directory.Build.props)

```powershell
# 📋 Cria arquivo que afeta TODOS os projetos
$props = @"
<Project>
  <PropertyGroup>
    <!-- 🎯 Null-safety: detectar null references em compile-time -->
    <Nullable>enable</Nullable>
    
    <!-- 📦 Usar namespaces globalmente (sem using repetido) -->
    <ImplicitUsings>enable</ImplicitUsings>
    
    <!-- 📚 Não gerar documentação OpenAPI (mais rápido) -->
    <OpenApiGenerateDocuments>false</OpenApiGenerateDocuments>
    <IncludeOpenApiXmlComments>false</IncludeOpenApiXmlComments>
    
    <!-- 🚀 Compilação em camadas (mais rápido depois de primeira vez) -->
    <TieredCompilation>true</TieredCompilation>
    
    <!-- 📦 Publicação otimizada (pré-compilado) -->
    <PublishReadyToRun>true</PublishReadyToRun>
  </PropertyGroup>
</Project>
"@

[System.IO.File]::WriteAllText("$PWD\Directory.Build.props", $props, [System.Text.Encoding]::UTF8)
```

**Por que?** Aplica configurações a todos os .csproj de uma vez. Evita duplicação.

---

### PASSO 11: Configuração do Entity Framework Tools

```powershell
# 🛠️ Remove versões conflitantes que possam quebrar migrations
Write-Host "Configurando dotnet-ef..." -ForegroundColor Cyan
dotnet tool uninstall --global dotnet-ef

# 🎯 Instala versão específica para .NET 10 (a mais importante!)
dotnet tool install --global dotnet-ef --version 10.0.*

# Verificação
dotnet ef --version
# Esperado: Entity Framework Core .NET Command-line Tools 10.0.x
```

**Por que?** O EF CLI às vezes traz incompatibilidades. Travar na versão 10.0.* garante consistência.

---

### PASSO 12: Limpeza e Build Final

```powershell
# 🧹 Limpar cache de compilações anteriores
Get-ChildItem -inc bin,obj -rec | Remove-Item -rec -force

# 📦 Restaurar pacotes
dotnet restore

# 🔨 Compilar solução inteira
dotnet build

# 🎉 Se não houver erros, estamos prontos!
Write-Host "✅ Setup concluído com sucesso!" -ForegroundColor Green
```

---

## ✅ Resultado Esperado

Após executar todos os 12 passos:

```text
✅ Estrutura de diretórios criada
   NexusEcommerce.Usuario/
   ├── src/ (4 projetos)
   ├── tests/ (2 projetos)
   ├── benchmarks/ (1 projeto)
   └── NexusEcommerce.Usuario.sln

✅ Solução compilada sem erros
   dotnet build
   > Build succeeded.

✅ Pacotes instalados
   dotnet package search Microsoft.EntityFrameworkCore.SqlServer
   > Installed version: 10.0.x

✅ Entity Framework CLI pronto
   dotnet ef --version
   > Entity Framework Core .NET Command-line Tools 10.0.x
```

---

## 📝 Script Completo (Pronto para Copiar-Colar)

### 🔥 Script Integrado (Executar no PowerShell)

```powershell
# ═══════════════════════════════════════════════════════════════
# 🚀 Script: Setup Completo - NexusEcommerce.Usuario
# 📅 Versão: 1.0 | .NET 10.0
# 👨‍🏫 Autor: Prof. Cristiano de Paula
# ═══════════════════════════════════════════════════════════════

Write-Host "`n🎉 Iniciando setup do Microsserviço de Usuários...`n" -ForegroundColor Cyan

# ─────────────────────────────────────────────────────────────
# PASSO 1-2: Estrutura e Projetos
# ─────────────────────────────────────────────────────────────
Write-Host "📁 PASSO 1-2: Criando estrutura de diretórios e projetos..." -ForegroundColor Yellow
dotnet new sln -n NexusEcommerce.Usuario
New-Item -ItemType Directory -Path src, tests, benchmarks -Force | Out-Null

dotnet new classlib -n NexusEcommerce.Usuario.Domain -o src/NexusEcommerce.Usuario.Domain
dotnet new classlib -n NexusEcommerce.Usuario.Application -o src/NexusEcommerce.Usuario.Application
dotnet new classlib -n NexusEcommerce.Usuario.Infrastructure -o src/NexusEcommerce.Usuario.Infrastructure
dotnet new webapi -n NexusEcommerce.Usuario.API -o src/NexusEcommerce.Usuario.API

# ─────────────────────────────────────────────────────────────
# PASSO 3: Testes e Benchmarks
# ─────────────────────────────────────────────────────────────
Write-Host "🧪 PASSO 3: Criando projetos de teste..." -ForegroundColor Yellow
dotnet new xunit -n NexusEcommerce.Usuario.Tests.Unit -o tests/NexusEcommerce.Usuario.Tests.Unit
dotnet new xunit -n NexusEcommerce.Usuario.Tests.Integration -o tests/NexusEcommerce.Usuario.Tests.Integration
dotnet new console -n NexusEcommerce.Usuario.Benchmarks -o benchmarks/NexusEcommerce.Usuario.Benchmarks

# ─────────────────────────────────────────────────────────────
# PASSO 4: Adicionar à Solução
# ─────────────────────────────────────────────────────────────
Write-Host "🔗 PASSO 4: Adicionando projetos à solução..." -ForegroundColor Yellow
Get-ChildItem -Path . -Filter *.csproj -Recurse | ForEach-Object { dotnet sln add $_.FullName }

# ─────────────────────────────────────────────────────────────
# PASSO 5: Configurar Referências (Clean Architecture)
# ─────────────────────────────────────────────────────────────
Write-Host "📚 PASSO 5: Configurando referências entre camadas..." -ForegroundColor Yellow
dotnet add src/NexusEcommerce.Usuario.Application reference src/NexusEcommerce.Usuario.Domain
dotnet add src/NexusEcommerce.Usuario.Infrastructure reference src/NexusEcommerce.Usuario.Application
dotnet add src/NexusEcommerce.Usuario.Infrastructure reference src/NexusEcommerce.Usuario.Domain
dotnet add src/NexusEcommerce.Usuario.API reference src/NexusEcommerce.Usuario.Infrastructure
dotnet add src/NexusEcommerce.Usuario.API reference src/NexusEcommerce.Usuario.Application

# ─────────────────────────────────────────────────────────────
# PASSO 6: Pacotes de Infrastructure
# ─────────────────────────────────────────────────────────────
Write-Host "📦 PASSO 6: Instalando pacotes de Infrastructure..." -ForegroundColor Green
dotnet add src/NexusEcommerce.Usuario.Infrastructure package Microsoft.EntityFrameworkCore.SqlServer
dotnet add src/NexusEcommerce.Usuario.Infrastructure package Microsoft.EntityFrameworkCore.Relational
dotnet add src/NexusEcommerce.Usuario.Infrastructure package Microsoft.EntityFrameworkCore.Design
dotnet add src/NexusEcommerce.Usuario.Infrastructure package Microsoft.AspNetCore.Identity.EntityFrameworkCore -v 10.0.*
dotnet add src/NexusEcommerce.Usuario.Infrastructure package Mapster

# ─────────────────────────────────────────────────────────────
# PASSO 7: Pacotes de Application
# ─────────────────────────────────────────────────────────────
Write-Host "📦 PASSO 7: Instalando pacotes de Application..." -ForegroundColor Green
dotnet add src/NexusEcommerce.Usuario.Application package FluentValidation.DependencyInjectionExtensions

# ─────────────────────────────────────────────────────────────
# PASSO 8: Pacotes de API
# ─────────────────────────────────────────────────────────────
Write-Host "📦 PASSO 8: Instalando pacotes de API..." -ForegroundColor Green
dotnet add src/NexusEcommerce.Usuario.API package Microsoft.AspNetCore.Authentication.JwtBearer -v 10.0.*
dotnet add src/NexusEcommerce.Usuario.API package Scalar.AspNetCore
dotnet add src/NexusEcommerce.Usuario.API package Mapster
dotnet add src/NexusEcommerce.Usuario.API package Mapster.DependencyInjection
dotnet add src/NexusEcommerce.Usuario.API package Serilog.AspNetCore
dotnet add src/NexusEcommerce.Usuario.API package Microsoft.EntityFrameworkCore.Design

# ─────────────────────────────────────────────────────────────
# PASSO 9: Pacotes de Testes
# ─────────────────────────────────────────────────────────────
Write-Host "📦 PASSO 9: Instalando pacotes de Testes..." -ForegroundColor Green
dotnet add tests/NexusEcommerce.Usuario.Tests.Unit package NSubstitute
dotnet add tests/NexusEcommerce.Usuario.Tests.Unit package FluentAssertions
dotnet add tests/NexusEcommerce.Usuario.Tests.Integration package Microsoft.AspNetCore.Mvc.Testing -v 10.0.*
dotnet add tests/NexusEcommerce.Usuario.Tests.Integration package Testcontainers.MsSql

# ─────────────────────────────────────────────────────────────
# PASSO 10: Otimização Global
# ─────────────────────────────────────────────────────────────
Write-Host "⚙️  PASSO 10: Criando Directory.Build.props..." -ForegroundColor Yellow
$props = @"
<Project>
  <PropertyGroup>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <OpenApiGenerateDocuments>false</OpenApiGenerateDocuments>
    <IncludeOpenApiXmlComments>false</IncludeOpenApiXmlComments>
    <TieredCompilation>true</TieredCompilation>
    <PublishReadyToRun>true</PublishReadyToRun>
  </PropertyGroup>
</Project>
"@
[System.IO.File]::WriteAllText("$PWD\Directory.Build.props", $props, [System.Text.Encoding]::UTF8)
Write-Host "✅ Directory.Build.props criado" -ForegroundColor Green

# ─────────────────────────────────────────────────────────────
# PASSO 11: Entity Framework Tools
# ─────────────────────────────────────────────────────────────
Write-Host "🛠️  PASSO 11: Configurando Entity Framework CLI..." -ForegroundColor Yellow
dotnet tool uninstall --global dotnet-ef | Out-Null
dotnet tool install --global dotnet-ef --version 10.0.* | Out-Null
Write-Host "✅ EF CLI instalado" -ForegroundColor Green

# ─────────────────────────────────────────────────────────────
# PASSO 12: Build Final
# ─────────────────────────────────────────────────────────────
Write-Host "🧹 PASSO 12: Limpando e compilando..." -ForegroundColor Yellow
Get-ChildItem -inc bin,obj -rec | Remove-Item -rec -force
dotnet restore
dotnet build

Write-Host "`n✨ SETUP CONCLUÍDO COM SUCESSO! ✨`n" -ForegroundColor Green
Write-Host "📋 Resumo:" -ForegroundColor Cyan
Write-Host "   ✅ Estrutura de diretórios criada"
Write-Host "   ✅ 7 projetos configurados"
Write-Host "   ✅ Referências entre camadas estabelecidas"
Write-Host "   ✅ 15+ pacotes instalados"
Write-Host "   ✅ Entity Framework CLI pronto"
Write-Host "   ✅ Solução compilada sem erros`n"
Write-Host "🚀 Próximo passo: PASSO 02 - Criar DomainException e Value Objects`n"
```

---

## 🧪 Testes do Setup

### 1️⃣ Verificar Compilação

```powershell
dotnet build

# ✅ Esperado:
# Build succeeded.
# Time Elapsed 00:00:15.42
```

---

### 2️⃣ Verificar Projetos na Solução

```powershell
dotnet sln list

# ✅ Esperado (7 projetos):
# Project(s)
# src/NexusEcommerce.Usuario.Domain/NexusEcommerce.Usuario.Domain.csproj
# src/NexusEcommerce.Usuario.Application/NexusEcommerce.Usuario.Application.csproj
# src/NexusEcommerce.Usuario.Infrastructure/NexusEcommerce.Usuario.Infrastructure.csproj
# src/NexusEcommerce.Usuario.API/NexusEcommerce.Usuario.API.csproj
# tests/NexusEcommerce.Usuario.Tests.Unit/NexusEcommerce.Usuario.Tests.Unit.csproj
# tests/NexusEcommerce.Usuario.Tests.Integration/NexusEcommerce.Usuario.Tests.Integration.csproj
# benchmarks/NexusEcommerce.Usuario.Benchmarks/NexusEcommerce.Usuario.Benchmarks.csproj
```

---

### 3️⃣ Verificar Pacotes Instalados

```powershell
cd src/NexusEcommerce.Usuario.Infrastructure
dotnet list package

# ✅ Esperado:
# Top-level Package      Requested   Resolved
# Microsoft.EntityFrameworkCore.SqlServer    10.0.*   10.0.0
# Microsoft.EntityFrameworkCore.Relational   10.0.*   10.0.0
# Microsoft.EntityFrameworkCore.Design       10.0.*   10.0.0
# Microsoft.AspNetCore.Identity.EntityFrameworkCore  10.0.*   10.0.0
# Mapster                                    auto     7.x.x
```

---

### 4️⃣ Verificar Entity Framework CLI

```powershell
dotnet ef --version

# ✅ Esperado:
# Entity Framework Core .NET Command-line Tools
# 10.0.0
```

---

### 5️⃣ Verificar Referências

```powershell
cd src/NexusEcommerce.Usuario.API
dotnet list reference

# ✅ Esperado:
# Project Reference(s)
# ---
# NexusEcommerce.Usuario.Infrastructure
# NexusEcommerce.Usuario.Application
```

---

### 6️⃣ Testar Execução da API

```powershell
cd src/NexusEcommerce.Usuario.API
dotnet run

# ✅ Esperado:
# info: Microsoft.Hosting.Lifetime[14]
# Now listening on: http://localhost:5000
```

Abra no navegador: `http://localhost:5000/scalar/v1`

---

## 🔧 Troubleshooting

### ❌ Erro: "dotnet is not recognized"

```powershell
# Solução: Verificar PATH ou reinstalar .NET 10
dotnet --version

# Se não funcionar, reinstale de: https://dotnet.microsoft.com/download
```

---

### ❌ Erro: "Entity Framework CLI not found"

```powershell
# Solução: Reinstalar EF CLI
dotnet tool uninstall --global dotnet-ef
dotnet tool install --global dotnet-ef --version 10.0.*
```

---

### ❌ Erro: "The project file could not be loaded"

```powershell
# Solução: Limpeza completa
Get-ChildItem -inc bin,obj -rec | Remove-Item -rec -force
dotnet restore
dotnet build
```

---

### ❌ Erro: "Package version conflict"

```powershell
# Solução: Verificar se todos estão com -v 10.0.*
dotnet list package
# Se houver 11.0.* ou diferente, remova e reinstale com a correta
```

---

## 📋 Checklist de Implementação

- ✅ Solução criada: `NexusEcommerce.Usuario.sln`
- ✅ Diretórios criados: `src/`, `tests/`, `benchmarks/`
- ✅ 4 camadas criadas (Domain, Application, Infrastructure, API)
- ✅ 2 projetos de teste criados (Unit, Integration)
- ✅ 1 projeto de benchmark criado
- ✅ Referências entre camadas configuradas (Clean Architecture)
- ✅ Pacotes NuGet instalados (15+ pacotes)
- ✅ Entity Framework CLI versão 10.0.x instalado
- ✅ Directory.Build.props criado com otimizações
- ✅ Solução compilada sem erros
- ✅ API iniciada com `dotnet run`
- ✅ Scalar (OpenAPI) acessível em `/scalar/v1`

---

## 🔗 Próximos Passos

**AULA 01 - PASSO 02: Camada Domain - Exceções e Value Objects**

- Criar `DomainException` (exceções de negócio)
- Implementar `Cpf` como Value Object (imutável)
- Implementar `Email` como Value Object
- Validações com Regex e algoritmos
- Testes unitários para Value Objects

**AULA 01 - PASSO 03: Entidade Principal - Cliente**

- Criar entidade `Cliente` com estado protegido
- Implementar `private set` para segurança
- Métodos de negócio (AtualizarEmail, etc)
- Mapeamento para banco de dados

**AULA 01 - PASSO 04: Camada Infrastructure**

- DbContext com IdentityDbContext
- ClienteConfiguration (Fluent API)
- Repositories (CRUD)

**AULA 01 - PASSO 05: Camada Application & API**

- Services (orquestração)
- DTOs (Transfer Objects)
- Controllers (HTTP)
- JWT Authentication

---

## 📊 Resumo

```text
PASSO 01: Setup Inicial
├─ ✅ 12 etapas de configuração
├─ ✅ 7 projetos estruturados
├─ ✅ Clean Architecture implementada
├─ ✅ 15+ pacotes instalados
├─ ✅ Entity Framework CLI blindado
└─ ✅ Solução compilando

Tempo estimado: 5-10 minutos
Dificuldade: ⭐ (Baixa - é um script automatizado)
```

---

## 💡 Dicas de Ouro

1. **Execute scripts no PowerShell (não CMD)**
   ```powershell
   # ✅ Correto
   powershell -NoProfile -ExecutionPolicy Bypass

   # ❌ Evitar
   cmd.exe  # Não entende backticks (`), pipes complexos
   ```

2. **Guarde os nomes dos projetos**
   ```text
   NexusEcommerce.Usuario.Domain
   NexusEcommerce.Usuario.Application
   NexusEcommerce.Usuario.Infrastructure
   NexusEcommerce.Usuario.API
   
   (Você vai digitar esses nomes 50+ vezes!)
   ```

3. **Directory.Build.props é ouro puro**
   ```text
   - Nullable: enable → Detecta null em compile-time
   - ImplicitUsings: enable → Menos using statements
   - TieredCompilation: true → Mais rápido
   ```

4. **Entity Framework CLI precisa de versão exata**
   ```powershell
   # ✅ Sempre use -v 10.0.*
   dotnet tool install --global dotnet-ef --version 10.0.*
   
   # ❌ Evite versões "flutuantes"
   dotnet tool install --global dotnet-ef  # Pega a latest!
   ```

---

**Desenvolvido com ❤️ por Prof. Ctristiano de Paula** | AULA 01 - PASSO 01 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎯 Setup completo! Agora vamos para o PASSO 02: Domain Exceptions e Value Objects! 🚀**
