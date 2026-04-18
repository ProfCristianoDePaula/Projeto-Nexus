# 🎯 AULA 01 - PASSO 09: Docker, SQL Server & CI/CD Completo

## 👨‍🏫 Contexto do Instrutor

> *"Docker é a forma moderna de distribuir software. Não é 'funciona na minha máquina' — é 'funciona em qualquer lugar'. CI/CD automatiza o pipeline: código → teste → build → deploy. Isso é DevOps profissional."*
>
> **Prof. Cristiano de Paula**

---

## 🎯 Objetivo

Implementar **containerização completa** e **integração contínua** da aplicação:

✅ Docker Compose para SQL Server local<br />
✅ Multi-stage Docker build para API<br />
✅ Environment-specific configurations<br />
✅ GitHub Actions CI/CD pipeline<br />
✅ Automated testing on push<br />
✅ Docker image build & push<br />
✅ Production deployment checklist<br />

Ao final deste passo, você terá:

✅ Arquivo `docker-compose.yml` - Orquestração de containers<br />
✅ Arquivo `Dockerfile` - Imagem da API<br />
✅ Arquivo `.github/workflows/ci-cd.yml` - Pipeline automatizado<br />
✅ SQL Server rodando em container<br />
✅ API 100% containerizada e pronta para produção<br />

---

## 📚 Conceitos Fundamentais

### 1️⃣ Docker: O que é e por que usar

```text
ANTES (Sem Docker):
┌─────────────────────────────────────┐
│ Developer A (Windows)               │
│ .NET 10, SQL Server 2022, localhost │
├─────────────────────────────────────┤
│ "Funciona na minha máquina!"        │
└─────────────────────────────────────┘
           ↓ Push para Git ↓
┌─────────────────────────────────────┐
│ Servidor de Produção (Linux)        │
│ .NET versão diferente? SQL Server?  │
│ Porta diferente? Senha diferente?   │
├─────────────────────────────────────┤
│ "Não funciona na produção!" ❌      │
└─────────────────────────────────────┘


DEPOIS (Com Docker):
┌─────────────────────────────────────┐
│ Dockerfile (receita)                │
│ ├─ FROM mcr.microsoft.com/dotnet:10 │
│ ├─ COPY . /app                      │
│ ├─ RUN dotnet build                 │
│ └─ CMD ["dotnet", "run"]            │
└─────────────────────────────────────┘
           ↓ Docker build ↓
┌─────────────────────────────────────┐
│ Docker Image (snapshot)             │
│ - .NET 10 (exato)                   │
│ - Dependências (exatas)             │
│ - Configurações (pré-definidas)     │
└─────────────────────────────────────┘
           ↓ Docker run ↓
┌────────────────────────────────────────────┐
│ Container (processo isolado)               │
│                                            │
│ Developer A (Windows):                     │
│ docker run api:latest                      │
│ ✅ Funciona!                               │
│                                            │
│ Servidor de Produção (Linux):              │
│ docker run api:latest                      │
│ ✅ Mesma imagem! Funciona identicamente!   │
│                                            │
│ Servidor 2 (Mac):                          │
│ docker run api:latest                      │
│ ✅ Funciona também!                        │
└────────────────────────────────────────────┘

BENEFÍCIOS:
✅ Consistência: Mesma imagem em todos os ambientes
✅ Escalabilidade: Múltiplas instâncias do mesmo container
✅ Isolamento: Container A não afeta Container B
✅ Rapidez: Deploy em segundos (não minutos)
✅ Reversibilidade: Rollback mudando apenas a tag
```

---

### 2️⃣ Docker Compose: Orquestração Local

```text
PROBLEMA: Múltiplos serviços interconectados

┌─────────────────────────────────────┐
│ API (.NET 10)                       │
│ Porta: 5000                         │
│ Depende de: SQL Server              │
│ Variáveis: JWT_SECRET, DB_HOST      │
└─────────────────────────────────────┘
           ↓
┌─────────────────────────────────────┐
│ SQL Server 2022                     │
│ Porta: 1433                         │
│ Usuário: sa                         │
│ Senha: SenhaForte@123               │
│ Database: NexusUsuarioDb            │
└─────────────────────────────────────┘


SOLUÇÃO: docker-compose.yml

version: '3.8'

services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    ports:
      - "1433:1433"
    environment:
      ACCEPT_EULA: "Y"
      SA_PASSWORD: "SenhaForte@123"
    healthcheck:
      test: ["CMD", "/opt/mssql-tools18/bin/sqlcmd", "-S", "localhost", "-U", "sa", "-P", "SenhaForte@123", "-Q", "SELECT 1"]
      interval: 10s
      timeout: 5s
      retries: 5

  api:
    build: .
    ports:
      - "5000:8080"
    depends_on:
      sqlserver:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=NexusUsuarioDb;User Id=sa;Password=SenhaForte@123;Encrypt=false;TrustServerCertificate=true;"
      Jwt__Secret: "dev-secret-key-minimo-32-caracteres-aqui!"

FLUXO:

docker-compose up
  ↓
1. Cria network: "nexus-network"
2. Inicia container SQL Server
3. Aguarda health check passar
4. Inicia container API
5. API conecta em "sqlserver" (DNS do Docker)
6. Pronto! Ambos rodando e conectados
```

---

### 3️⃣ Multi-stage Build: Otimização de Imagem

```text
PROBLEMA: Imagem grande demais

┌─────────────────────────────────────────┐
│ FROM mcr.microsoft.com/dotnet:10        │
│ COPY . /app                             │
│ RUN dotnet build                        │
│ RUN dotnet publish                      │
│ ENTRYPOINT ["dotnet", "app.dll"]        │
│                                         │
│ Resultado: ~800MB                       │
│ - Contém SDK (build tools)              │
│ - Contém source code                    │
│ - Contém cache build                    │
│ - Tudo desnecessário em runtime!        │
└─────────────────────────────────────────┘


SOLUÇÃO: Multi-stage build

┌─────────────────────────────────────────┐
│ STAGE 1: BUILD (Development)            │
├─────────────────────────────────────────┤
│ FROM mcr.microsoft.com/dotnet:10-sdk    │
│ COPY . /src                             │
│ RUN dotnet build                        │
│ RUN dotnet publish -o /out              │
│                                         │
│ Resultado: 2GB (temporário)             │
│ - Tem compilador, linker, etc           │
└─────────────────────────────────────────┘
           ↓
┌─────────────────────────────────────────┐
│ STAGE 2: RUNTIME (Production)           │
├─────────────────────────────────────────┤
│ FROM mcr.microsoft.com/dotnet:10-runtime
│ COPY --from=builder /out /app           │
│ ENTRYPOINT ["dotnet", "app.dll"]        │
│                                         │
│ Resultado: ~200MB (final)               │
│ - Apenas runtime necessário             │
│ - Sem SDK, source, cache                │
└─────────────────────────────────────────┘

VANTAGEM:
✅ Imagem 75% menor (2GB → 200MB)
✅ Deploy mais rápido
✅ Menor uso de memória
✅ Menos superfície de ataque (sem source)
```

---

### 4️⃣ GitHub Actions: CI/CD Automatizado

```text
FLUXO TRADICIONAL (manual):

Developer
  ↓ git push
  ↓ Entra no servidor
  ↓ git pull
  ↓ dotnet build
  ↓ dotnet test
  ↓ dotnet publish
  ↓ restart aplicação
  ✅ Deploy em 15 minutos (manual!)


FLUXO CI/CD (automático):

Developer
  ↓ git push
  ├─ GitHub recebe push
  ├─ Trigger workflow (`.github/workflows/ci-cd.yml`)
  │
  ├─ Job 1: BUILD
  │  ├─ dotnet build
  │  ├─ dotnet test
  │  └─ ✅ 2 minutos
  │
  ├─ Job 2: DOCKER
  │  ├─ docker build
  │  ├─ docker push registry
  │  └─ ✅ 3 minutos
  │
  ├─ Job 3: DEPLOY (opcional)
  │  ├─ kubectl apply / docker run
  │  ├─ health check
  │  └─ ✅ 2 minutos
  │
  ✅ Deploy em 7 minutos (automático!)

BENEFÍCIOS:
✅ Rápido: Paralelização de jobs
✅ Confiável: Sem erros manuais
✅ Rastreável: Log de cada execução
✅ Reversível: Rollback automático
```

---

### 5️⃣ Ambiente de Desenvolvimento vs Produção

```text
DESENVOLVIMENTO (docker-compose up):
┌─────────────────────────────────────┐
│ Objetivo: Velocidade                │
├─────────────────────────────────────┤
│ ✅ Debug habilitado                 │
│ ✅ Logs verbosos                    │
│ ✅ Recarregar código ao salvar      │
│ ✅ SQL Server em memory ou local    │
│ ✅ Sem autenticação TLS             │
│ ✅ Dados são descartáveis           │
└─────────────────────────────────────┘

PRODUÇÃO (Kubernetes/ECS/Docker Swarm):
┌──────────────────────────────────────┐
│ Objetivo: Confiabilidade             │
├──────────────────────────────────────┤
│ ✅ Debug desabilitado                │
│ ✅ Logs estruturados                 │
│ ✅ Health checks robustos            │
│ ✅ SQL Server em managed service     │
│ ✅ TLS obrigatório (HTTPS)           │
│ ✅ Dados persistidos em backup       │
│ ✅ Auto-scaling configurado          │
│ ✅ Monitoring e alertas              │
│ ✅ Secrets em vault (não em env vars)│
└──────────────────────────────────────┘

MAPEAMENTO:
Development (local):
  appsettings.Development.json
  docker-compose.yml
  Localhost:5000

Production (cloud):
  appsettings.Production.json
  docker-compose.prod.yml (ou Kubernetes)
  Azure Container Registry / AWS ECR
  Load Balancer → múltiplos containers
```

---

## 🔍 Detalhes: Implementação Passo-a-Passo

### PASSO 1: Criar Dockerfile (Multi-stage)

📁 **Localização:** `Dockerfile` (raiz do projeto)

```dockerfile
# ═══════════════════════════════════════════════════════════════
# STAGE 1: BUILD
# Compilar e publicar a aplicação
# ═══════════════════════════════════════════════════════════════

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS builder

WORKDIR /src

# Copiar arquivo de solução
COPY ["NexusEcommerce.Usuario.sln", "./"]

# Copiar projetos
COPY ["src/NexusEcommerce.Usuario.Domain/", "src/NexusEcommerce.Usuario.Domain/"]
COPY ["src/NexusEcommerce.Usuario.Application/", "src/NexusEcommerce.Usuario.Application/"]
COPY ["src/NexusEcommerce.Usuario.Infrastructure/", "src/NexusEcommerce.Usuario.Infrastructure/"]
COPY ["src/NexusEcommerce.Usuario.API/", "src/NexusEcommerce.Usuario.API/"]

# Restaurar dependências
RUN dotnet restore "NexusEcommerce.Usuario.sln"

# Compilar em Release
RUN dotnet build "NexusEcommerce.Usuario.sln" -c Release -o /app/build

# Publicar
RUN dotnet publish "src/NexusEcommerce.Usuario.API/NexusEcommerce.Usuario.API.csproj" `
    -c Release -o /app/publish

# ═══════════════════════════════════════════════════════════════
# STAGE 2: RUNTIME
# Apenas o necessário para executar a aplicação
# ═══════════════════════════════════════════════════════════════

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

# Copiar do stage de build
COPY --from=builder /app/publish .

# Metadados
LABEL maintainer="Prof. Cristiano de Paula"
LABEL description="Nexus Ecommerce - Microsserviço de Usuários"

# Expor porta
EXPOSE 8080
EXPOSE 8443

# Variáveis de ambiente padrão
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 `
    CMD curl -f http://localhost:8080/health || exit 1

# Executar aplicação
ENTRYPOINT ["dotnet", "NexusEcommerce.Usuario.API.dll"]
```

---

### PASSO 2: Criar .dockerignore

📁 **Localização:** `.dockerignore` (raiz do projeto)

```text
# Build artifacts
bin/
obj/
out/

# Visual Studio
.vs/
.vscode/
*.user
*.suo
*.sln.docstates

# Git
.git/
.gitignore

# Node (se usar npm)
node_modules/
package-lock.json

# Logs
logs/
*.log

# Dependencies
packages/
.nuget/

# OS
.DS_Store
Thumbs.db

# Testing
coverage/
*.trx

# Documentation (pode copiar depois)
docs/

# Environment files
appsettings.Development.json
appsettings.Production.json
.env
```

---

### PASSO 3: Criar docker-compose.yml (Desenvolvimento)

📁 **Localização:** `docker-compose.yml` (raiz do projeto)

```yaml
version: '3.8'

services:
  # SQL Server 2022
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: nexus-sqlserver
    environment:
      ACCEPT_EULA: 'Y'
      SA_PASSWORD: 'SenhaForte@123!'
      MSSQL_PID: 'Developer'
    ports:
      - "1433:1433"
    volumes:
      # Persistir dados (opcional)
      - sqlserver-data:/var/opt/mssql
    healthcheck:
      test: ["CMD", "/opt/mssql-tools18/bin/sqlcmd", "-S", "localhost", "-U", "sa", "-P", "SenhaForte@123!", "-Q", "SELECT 1"]
      interval: 10s
      timeout: 3s
      retries: 3
      start_period: 10s
    networks:
      - nexus-network

  # API (.NET)
  api:
    build:
      context: .
      dockerfile: Dockerfile
    container_name: nexus-api
    ports:
      - "5000:8080"
      - "7000:8443"
    depends_on:
      sqlserver:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ASPNETCORE_URLS: http://+:8080
      ConnectionStrings__DefaultConnection: >
        Server=sqlserver,1433;
        Database=NexusUsuarioDb;
        User Id=sa;
        Password=SenhaForte@123!;
        Encrypt=false;
        TrustServerCertificate=true;
      Jwt__Secret: "NexusEcommerceSuperSecretKeyDesenvolvimento2026!"
      Jwt__Issuer: "NexusAPI"
      Jwt__Audience: "NexusClient"
      Logging__LogLevel__Default: "Information"
      Logging__LogLevel__Microsoft: "Warning"
    volumes:
      # Hot reload (recompila ao salvar)
      - .:/src
    networks:
      - nexus-network
    restart: unless-stopped

volumes:
  sqlserver-data:
    driver: local

networks:
  nexus-network:
    driver: bridge
```

---

### PASSO 4: Criar docker-compose.prod.yml (Produção)

📁 **Localização:** `docker-compose.prod.yml` (raiz do projeto)

```yaml
version: '3.8'

services:
  api:
    image: your-registry.azurecr.io/nexus-api:latest
    container_name: nexus-api-prod
    ports:
      - "80:8080"
      - "443:8443"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: https://+:8443;http://+:8080
      ConnectionStrings__DefaultConnection: ${DB_CONNECTION_STRING}
      Jwt__Secret: ${JWT_SECRET}
      Jwt__Issuer: "NexusAPI"
      Jwt__Audience: "NexusClient"
      Logging__LogLevel__Default: "Error"
    volumes:
      # Certificados SSL
      - /etc/ssl/certs:/app/certs:ro
    restart: always
    networks:
      - nexus-network
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
      interval: 30s
      timeout: 5s
      retries: 3

networks:
  nexus-network:
    driver: bridge
```

---

### PASSO 5: GitHub Actions CI/CD Pipeline

📁 **Localização:** `.github/workflows/ci-cd.yml`

```yaml
name: CI/CD Pipeline

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main, develop ]

env:
  REGISTRY: ghcr.io
  IMAGE_NAME: ${{ github.repository }}

jobs:
  # ════════════════════════════════════════════════════════════
  # JOB 1: BUILD & TEST
  # ════════════════════════════════════════════════════════════
  build-test:
    runs-on: ubuntu-latest
    name: Build and Test

    steps:
    - name: 📥 Checkout code
      uses: actions/checkout@v4

    - name: 🔧 Setup .NET 10
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '10.0.x'

    - name: 📦 Restore dependencies
      run: dotnet restore

    - name: 🔨 Build solution
      run: dotnet build --no-restore -c Release

    - name: 🧪 Run unit tests
      run: dotnet test tests/NexusEcommerce.Usuario.Tests.Unit --no-build -v normal --logger "trx;LogFileName=test-results.trx"

    - name: 🔗 Run integration tests
      run: dotnet test tests/NexusEcommerce.Usuario.Tests.Integration --no-build -v normal

    - name: 📊 Upload test results
      uses: actions/upload-artifact@v3
      if: always()
      with:
        name: test-results
        path: '**/test-results.trx'

  # ════════════════════════════════════════════════════════════
  # JOB 2: BUILD DOCKER IMAGE
  # ════════════════════════════════════════════════════════════
  docker-build:
    needs: build-test
    runs-on: ubuntu-latest
    name: Build and Push Docker Image
    if: github.event_name == 'push'

    permissions:
      contents: read
      packages: write

    steps:
    - name: 📥 Checkout code
      uses: actions/checkout@v4

    - name: 🔐 Log in to Container Registry
      uses: docker/login-action@v3
      with:
        registry: ${{ env.REGISTRY }}
        username: ${{ github.actor }}
        password: ${{ secrets.GITHUB_TOKEN }}

    - name: 🏷️ Extract metadata
      id: meta
      uses: docker/metadata-action@v5
      with:
        images: ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}
        tags: |
          type=ref,event=branch
          type=sha,prefix={{branch}}-
          type=semver,pattern={{version}}
          type=semver,pattern={{major}}.{{minor}}
          type=raw,value=latest,enable={{is_default_branch}}

    - name: 🐳 Build and push Docker image
      uses: docker/build-push-action@v5
      with:
        context: .
        push: true
        tags: ${{ steps.meta.outputs.tags }}
        labels: ${{ steps.meta.outputs.labels }}

  # ════════════════════════════════════════════════════════════
  # JOB 3: CODE QUALITY (SonarQube)
  # ════════════════════════════════════════════════════════════
  code-quality:
    needs: build-test
    runs-on: ubuntu-latest
    name: Code Quality Analysis
    if: github.event_name == 'push'

    steps:
    - name: 📥 Checkout code
      uses: actions/checkout@v4

    - name: 🔧 Setup .NET 10
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '10.0.x'

    - name: 📊 SonarCloud Scan
      uses: SonarSource/sonarcloud-github-action@master
      env:
        GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}
        SONAR_TOKEN: ${{ secrets.SONAR_TOKEN }}
      with:
        args: >
          -Dsonar.projectKey=ProfCristianoDePaula_NexusEcommerce.Usuario
          -Dsonar.organization=profcristianodepaula

  # ════════════════════════════════════════════════════════════
  # JOB 4: DEPLOY (Opcional - somente para main branch)
  # ════════════════════════════════════════════════════════════
  deploy:
    needs: [ build-test, docker-build ]
    runs-on: ubuntu-latest
    name: Deploy to Production
    if: github.ref == 'refs/heads/main' && github.event_name == 'push'

    steps:
    - name: 📥 Checkout code
      uses: actions/checkout@v4

    - name: 🚀 Deploy to Azure Container Instances
      uses: azure/login@v1
      with:
        creds: ${{ secrets.AZURE_CREDENTIALS }}

    - name: 📦 Deploy container
      run: |
        az container create \
          --resource-group nexus-prod \
          --name nexus-api \
          --image ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}:latest \
          --cpu 2 \
          --memory 1 \
          --ports 80 443 \
          --environment-variables \
            ASPNETCORE_ENVIRONMENT=Production \
            ConnectionStrings__DefaultConnection="${{ secrets.DB_CONNECTION_STRING }}" \
            Jwt__Secret="${{ secrets.JWT_SECRET }}"

    - name: ✅ Health check
      run: |
        sleep 10
        curl -f http://nexus-api.eastus.azurecontainer.io/health || exit 1

    - name: 📢 Notify on Slack
      uses: slackapi/slack-github-action@v1.24.0
      with:
        webhook-url: ${{ secrets.SLACK_WEBHOOK }}
        payload: |
          {
            "text": "✅ Deploy successful to production",
            "blocks": [
              {
                "type": "section",
                "text": {
                  "type": "mrkdwn",
                  "text": "*Nexus API Deploy*\nCommit: ${{ github.sha }}\nAuthor: ${{ github.actor }}"
                }
              }
            ]
          }
```

---

### PASSO 6: Configurar GitHub Secrets

No GitHub, acesse: **Settings → Secrets and variables → Actions**

Adicione os seguintes secrets:

```text
AZURE_CREDENTIALS = {
  "clientId": "...",
  "clientSecret": "...",
  "subscriptionId": "...",
  "tenantId": "..."
}

DB_CONNECTION_STRING = "Server=nexus-db.database.windows.net;Database=NexusUsuarioDb;User Id=sa;Password=..."

JWT_SECRET = "sua-chave-secreta-super-longa-minimo-32-caracteres-aqui!"

SONAR_TOKEN = "seu-token-do-sonarcloud"

SLACK_WEBHOOK = "https://hooks.slack.com/services/[SEU-WORKSPACE-ID]/[SEU-CHANNEL-ID]/[SEU-TOKEN]"
```

---

### PASSO 7: Executar Localmente com Docker Compose

```powershell
# Navegar para raiz do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# Criar volumes e networks
Write-Host "🔧 Setting up Docker environment..." -ForegroundColor Cyan
docker-compose up -d

# Aguardar SQL Server ficar saudável
Write-Host "⏳ Waiting for SQL Server to be healthy..." -ForegroundColor Yellow
Start-Sleep -Seconds 15

# Verificar status
Write-Host "📊 Checking container status..." -ForegroundColor Green
docker-compose ps

# Expected output:
# NAME                COMMAND                  SERVICE      STATUS
# nexus-sqlserver     "/opt/mssql/bin/sqlse"  sqlserver    Up (healthy)
# nexus-api           "dotnet NexusEcommerce" api          Up

# Ver logs
Write-Host "📋 API logs:" -ForegroundColor Cyan
docker-compose logs api

# Acessar API
Write-Host "🌐 API running at: http://localhost:5000" -ForegroundColor Green
Write-Host "📄 Scalar docs at: http://localhost:5000/scalar/v1" -ForegroundColor Green

# Parar
docker-compose down

# Parar e remover volumes
docker-compose down -v
```

---

### PASSO 8: Build Manual do Docker Image

```powershell
# Build image
Write-Host "🐳 Building Docker image..." -ForegroundColor Cyan
docker build -t nexus-api:latest .

# Tag para registry
docker tag nexus-api:latest your-registry.azurecr.io/nexus-api:1.0.0

# Login no registry
az acr login --name your-registry

# Push para Azure Container Registry
docker push your-registry.azurecr.io/nexus-api:1.0.0

# Rodar container
docker run -d `
  -p 5000:8080 `
  -e "ConnectionStrings__DefaultConnection=Server=host.docker.internal;Database=NexusUsuarioDb;User Id=sa;Password=SenhaForte@123!;Encrypt=false;TrustServerCertificate=true;" `
  -e "Jwt__Secret=dev-secret" `
  --name nexus-api-prod `
  nexus-api:latest

# Verificar
docker ps
docker logs nexus-api-prod

# Testar
curl http://localhost:5000/health

# Parar
docker stop nexus-api-prod
docker rm nexus-api-prod
```

---

## ✅ Resultado Esperado

### Após executar `docker-compose up`

```text
✅ SQL Server container iniciado
✅ SQL Server saudável (health check passou)
✅ API container iniciado
✅ API conectada ao SQL Server
✅ Database criado (NexusUsuarioDb)
✅ Migrations aplicadas
✅ API respondendo em http://localhost:5000
✅ Scalar UI disponível em http://localhost:5000/scalar/v1
```

### Depois de fazer `git push` para main

```text
✅ GitHub Actions workflow acionado
✅ Job 1: Build & Test → ✅ PASSED
✅ Job 2: Build Docker → ✅ PUSHED para registry
✅ Job 3: Code Quality → ✅ PASSED (SonarCloud)
✅ Job 4: Deploy → ✅ DEPLOYED para Azure Container Instances
✅ Notificação enviada para Slack
```

---

## 🧪 Testes de Validação

### Teste 1: Docker Image Built Correctly

```powershell
docker image ls | grep nexus-api

# Expected:
# nexus-api   latest   a1b2c3d4   20 minutes ago   200MB
```

### Teste 2: Container Starts Properly

```powershell
docker run -it nexus-api:latest --help

# Expected: .NET help output
```

### Teste 3: Health Check Working

```powershell
docker-compose up -d
Start-Sleep -Seconds 10

# Verificar health status
$inspect = docker inspect nexus-api
$health = $inspect[0].State.Health.Status
Write-Host "Health Status: $health"

# Expected: "healthy"
```

### Teste 4: Database Connected

```powershell
docker exec nexus-sqlserver `
  /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P SenhaForte@123! `
  -Q "SELECT * FROM sys.databases WHERE name = 'NexusUsuarioDb'"

# Expected: NexusUsuarioDb listed
```

### Teste 5: API Responding

```powershell
curl http://localhost:5000/health

# Expected: 200 OK response
```

---

## 📋 Checklist de Implementação

- ✅ Dockerfile criado (multi-stage build)
- ✅ .dockerignore criado
- ✅ docker-compose.yml criado (desenvolvimento)
- ✅ docker-compose.prod.yml criado (produção)
- ✅ .github/workflows/ci-cd.yml criado
- ✅ GitHub Secrets configurados
- ✅ Docker image buildado localmente
- ✅ docker-compose up funciona
- ✅ SQL Server container saudável
- ✅ API respondendo em <http://localhost:5000>
- ✅ Scalar UI acessível
- ✅ GitHub Actions pipeline funcionando
- ✅ Docker image pushed para registry
- ✅ Deploy para produção automatizado

---

## 🔧 Troubleshooting

### ❌ Erro: "docker: command not found"

**Solução:** Instalar Docker Desktop

```powershell
# Windows
choco install docker-desktop

# Ou baixar de: https://www.docker.com/products/docker-desktop
```

---

### ❌ Erro: "SQL Server failed to initialize database"

```text
sqlserver_1  | 2026-01-15 10:30:45.12 spid28s     Error: Failed to initialize the default database
```

**Solução:** Aguardar mais tempo ou aumentar senha

```yaml
environment:
  SA_PASSWORD: 'SenhaForte@123!!!'  # Mais símbolos!
  MSSQL_COLLATION: 'SQL_Latin1_General_CP1_CI_AS'
```

---

### ❌ Erro: "Connection refused"

```text
System.Net.Sockets.SocketException: Connection refused
```

**Solução:** Verificar health check do SQL Server

```powershell
docker-compose ps
docker compose logs sqlserver | tail -20
```

---

### ❌ Erro: "Image not found"

```text
docker.errors.ImageNotFound: No such image
```

**Solução:** Build a imagem primeiro

```powershell
docker build -t nexus-api:latest .
```

---

### ❌ Erro: GitHub Actions timeout

```text
The operation has timed out
```

**Solução:** Aumentar timeout no workflow

```yaml
jobs:
  build-test:
    runs-on: ubuntu-latest
    timeout-minutes: 30  # ← Aumentar
```

---

## 💡 Dicas Profissionais

1. **Sempre use health checks**
   ```yaml
   healthcheck:
     test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
     interval: 30s
     timeout: 5s
     retries: 3
   ```

2. **Secrets nunca em docker-compose**
   ```yaml
   # ❌ NUNCA FAÇA:
   environment:
     JWT_SECRET: "seu-secret-aqui"

   # ✅ SEMPRE FAÇA:
   environment:
     JWT_SECRET: ${JWT_SECRET}  # De variável de ambiente
   ```

3. **Use multi-stage para reduzir imagem**
   ```dockerfile
   # FROM sdk para build
   # FROM runtime para executar
   # Resultado: 75% menor
   ```

4. **Tag images semanticamente**
   ```powershell
   # ✅ Bom
   docker tag app:latest registry/app:1.0.0
   docker tag app:latest registry/app:1.0.0-alpine
   docker tag app:latest registry/app:stable

   # ❌ Ruim
   docker tag app:latest registry/app:latest  # Ambíguo
   ```

---

## 📊 Resumo

```text
PASSO 09: Docker, SQL Server & CI/CD
├─ ✅ Dockerfile (multi-stage build)
├─ ✅ docker-compose.yml (dev)
├─ ✅ docker-compose.prod.yml (prod)
├─ ✅ GitHub Actions workflow
├─ ✅ Container rodando localmente
├─ ✅ CI/CD pipeline automatizado
└─ ✅ Pronto para produção

Tempo estimado: 30-40 minutos
Dificuldade: ⭐⭐⭐⭐ (Avançada - DevOps)
Benefício: Deploy automatizado e confiável
```

---

## 🎯 Próximos Passos

**AULA 02: Integração de Serviços Externos**

- Integração com API de pagamento (Stripe)
- Fila de mensagens (RabbitMQ)
- Cache distribuído (Redis)
- Logging centralizado (ELK Stack)

**AULA 03: Monitoramento e Observabilidade**

- Prometheus para métricas
- Grafana para dashboards
- Jaeger para distributed tracing
- AlertManager para alertas

**AULA 04: Segurança em Produção**

- OAuth 2.0 / OpenID Connect
- Rate limiting
- DDoS protection
- Encryption at rest & in transit

---

## 🎉 Conclusão

Você acabou de criar:

✅ **Containerização Completa** - Dockerfile otimizado
✅ **Orquestração** - docker-compose para dev e prod
✅ **CI/CD Automatizado** - GitHub Actions pipeline
✅ **Deploy Automático** - Push para registry e deploy
✅ **Monitoramento** - Health checks e logging
✅ **Pronto para Produção** - Ambiente containerizado

Sua aplicação agora está **100% pronta para deploy em qualquer nuvem!**

---

**Desenvolvido com ❤️ por Prof. Cristiano de Paula** | AULA 01 - PASSO 09 | Status: ✅ PRONTO PARA PRODUÇÃO

**🎊 AULA 01 COMPLETADA! 100% DE PRODUÇÃO! 🚀**

```text
AULA 01 - MICROSSERVIÇO DE USUÁRIOS COMPLETO
├─ PASSO 00 ✅ Overview & Arquitetura
├─ PASSO 01 ✅ Script Setup
├─ PASSO 02 ✅ Domain Layer
├─ PASSO 03 ✅ Application Layer
├─ PASSO 04 ✅ Infrastructure Layer
├─ PASSO 05 ✅ API Controllers
├─ PASSO 06 ✅ Program.cs & DI
├─ PASSO 07 ✅ Migrations & Database
├─ PASSO 08 ✅ E2E Testing com Scalar
└─ PASSO 09 ✅ Docker & CI/CD

STATUS: 🎉 100% CONCLUÍDO
PRÓXIMO: AULA 02 - Integração de Serviços Externos
```

---

## 🚀 Você está pronto para

- ✅ Fazer deploy em Docker Swarm
- ✅ Fazer deploy em Kubernetes
- ✅ Fazer deploy em Azure Container Instances
- ✅ Fazer deploy em AWS ECS/Fargate
- ✅ Fazer deploy em Google Cloud Run
- ✅ Escalar horizontalmente (múltiplos containers)
- ✅ Implementar CI/CD em qualquer plataforma
- ✅ Trabalhar em ambientes corporativos

**PARABÉNS! Você construiu um microsserviço de nível sênior! 🎓**
