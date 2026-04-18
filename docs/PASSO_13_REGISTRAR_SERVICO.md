# 🔧 PASSO 13: Registrar IAutenticacaoService em Program.cs

## 📋 Resumo

Registro da interface `IAutenticacaoService` e sua implementação `AutenticacaoService` no container de Injeção de Dependência (DI) do ASP.NET Core. Este passo é crucial para que o `AuthController` possa usar o serviço.

---

## 🎯 Objetivo

Mapear a interface `IAutenticacaoService` para sua implementação `AutenticacaoService` no `Program.cs`, permitindo que o container de DI injete a instância automaticamente no `AuthController`.

---

## 🔑 Conceitos

### Injeção de Dependência (DI) em ASP.NET Core

```csharp
// ❌ SEM DI - Acoplamento forte
public class AuthController
{
    private readonly AutenticacaoService _service = new AutenticacaoService(...);
    // Problemático: difícil de testar, altamente acoplado
}

// ✅ COM DI - Desacoplamento via interface
public class AuthController(IAutenticacaoService service) : ControllerBase
{
    // Vantagens:
    // 1. Fácil de testar (mock da interface)
    // 2. Flexível (trocar implementação sem mudar controller)
    // 3. Segue SOLID principles (Dependency Inversion)
}
```

### Ciclo de Vida dos Serviços

```csharp
// 3 ciclos de vida possíveis em ASP.NET Core:

1. AddTransient<IService, Service>()
   - Nova instância a CADA injeção
   - Uso: Stateless services, helpers
   - Exemplo: Logger (sem estado)
   
2. AddScoped<IService, Service>()  // ← USAREMOS ESTE
   - Uma instância POR requisição HTTP
   - Compartilhada dentro da mesma requisição
   - Uso: Services com DbContext
   - Exemplo: ClienteService, AutenticacaoService
   
3. AddSingleton<IService, Service>()
   - UMA ÚNICA instância para toda a aplicação
   - Compartilhada entre todas as requisições
   - Uso: Configurações imutáveis
   - Exemplo: IConfiguration, IMapper
```

### Por que Scoped para AutenticacaoService?

```csharp
// AutenticacaoService usa ApplicationDbContext
public class AutenticacaoService
{
    public AutenticacaoService(
        UserManager<IdentityUser> userManager,
        ApplicationDbContext context,  // ← DbContext é Scoped
        IClienteService clienteService,
        ITokenService tokenService)
    {
        // ...
    }
}

// DbContext DEVE ser Scoped:
// - Cada requisição HTTP tem seu próprio DbContext
// - Rastreia mudanças específicas da requisição
// - Libera recursos ao final da requisição
// - Evita problemas de concorrência
```

---

## 📊 Arquitetura de DI Atual

```
Program.cs (Registro de Serviços)
    ↓
builder.Services.AddScoped<ITokenService, TokenService>()
    ↓
builder.Services.AddScoped<IClienteService, ClienteService>()
    ↓
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>()  ← NOVO!
    ↓
Container de DI
    ↓
AuthController(IAutenticacaoService service)  ← Injeção automática
```

---

## 🔗 Dependências do AutenticacaoService

```csharp
public class AutenticacaoService(
    UserManager<IdentityUser> userManager,        // ✅ Já registrado (Identity)
    ApplicationDbContext context,                 // ✅ Já registrado (DbContext)
    IClienteService clienteService,               // ✅ Já registrado (PASSO X)
    ITokenService tokenService)                   // ✅ Já registrado (PASSO 08)
    : IAutenticacaoService
{
    // Todas as dependências já estão registradas!
}
```

---

## 📝 Mudança Necessária

### Arquivo: `src/NexusEcommerce.Usuario.API/Program.cs`

**Localização:** Seção "2. INJEÇÃO DE DEPENDÊNCIA (DI)"

**Antes:**
```csharp
// 2. INJEÇÃO DE DEPENDÊNCIA (DI)
builder.Services.AddHttpClient<IConsultaCepService, ViaCepService>();
builder.Services.AddScoped<IClienteService, ClienteService>();

// TokenService: Geração e validação de JWT + Refresh Tokens
builder.Services.AddScoped<ITokenService, TokenService>();
```

**Depois:**
```csharp
// 2. INJEÇÃO DE DEPENDÊNCIA (DI)
builder.Services.AddHttpClient<IConsultaCepService, ViaCepService>();
builder.Services.AddScoped<IClienteService, ClienteService>();

// TokenService: Geração e validação de JWT + Refresh Tokens
builder.Services.AddScoped<ITokenService, TokenService>();

// ✨ NOVO: AutenticacaoService (PASSO 13)
// Orquestra todas as operações de autenticação e autorização
// Usa: UserManager, ApplicationDbContext, IClienteService, ITokenService
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();
```

---

## ✅ Validação

Após adicionar a linha, verifique:

```bash
# 1. Build sem erros
dotnet build

# 2. AuthController compila corretamente
# O container de DI consegue resolver todas as dependências

# 3. Não há conflitos de ciclo de vida
# Scoped → Scoped ✅
# Scoped → Singleton ✅
# Singleton → Scoped ❌ (não permitido)
```

---

## 🚀 Próximos Passos

### ✅ Após PASSO 13

1. ✅ AuthController compilará sem erros
2. ✅ Container de DI resolverá `IAutenticacaoService` automaticamente
3. ✅ Endpoints estarão prontos para testar

### ⏳ PASSO 14 (Próximo)

Criar migrations de banco:
```bash
dotnet ef migrations add AULA02_AddRefreshToken
dotnet ef database update
```

---

## 📚 Referências

- **Program.cs**: `src/NexusEcommerce.Usuario.API/Program.cs`
- **IAutenticacaoService**: `src/NexusEcommerce.Usuario.Application/Interfaces/IAutenticacaoService.cs`
- **AutenticacaoService**: `src/NexusEcommerce.Usuario.Infrastructure/Services/AutenticacaoService.cs`
- **AuthController**: `src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs`

---

## ✅ Checklist

- [ ] Linha adicionada em Program.cs
- [ ] Build bem-sucedido
- [ ] Nenhum erro de compilação
- [ ] Container de DI resolve `IAutenticacaoService`
