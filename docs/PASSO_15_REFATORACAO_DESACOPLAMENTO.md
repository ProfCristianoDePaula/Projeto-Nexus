# 🔄 Refatoração: Desacoplamento de Autenticação e Entidades de Negócio

**Data:** 14 de Abril de 2026  
**PASSO:** 15 (Continuação)  
**Status:** ✅ Refatoração Concluída  

---

## 📌 O Problema

### ❌ Arquitetura Anterior (Acoplada)
```csharp
RegistrarAsync()
├── 1. Criar IdentityUser (Autenticação)
└── 2. Criar Cliente (Entidade de Negócio)
    └── Problema: Força a criação de Cliente imediatamente
```

**Problemas com essa abordagem:**
1. ❌ Autenticação acoplada à entidade de negócio
2. ❌ Obriga criação de Cliente no registro
3. ❌ Não permite outros tipos de usuários (Admin, Moderador, Gerenciador)
4. ❌ CPF é obrigatório mas o usuário pode não ter ainda
5. ❌ Erros no Cliente quebram o registro inteiro
6. ❌ HTTP 500 ao tentar criar Cliente

---

## ✅ A Solução: Desacoplamento

### ✅ Nova Arquitetura (Desacoplada)

```
Fluxo de Registro (PASSO 15):
POST /api/auth/registrar
├── Email + Senha
└── Criar APENAS IdentityUser (Autenticação)
    └── HTTP 200 OK

Fluxo de Completar Perfil (PASSO 16):
POST /api/auth/completar-perfil
├── IdentityId + Nome + CPF + Endereço
└── Criar Cliente (Entidade de Negócio)
    └── HTTP 200 OK

Fluxo de Login:
POST /api/auth/login
├── Email + Senha
└── Buscar Cliente (se existir)
    └── HTTP 200 OK + JWT + RefreshToken
```

### 🎯 Princípios Aplicados

#### 1. Separação de Responsabilidades
```csharp
// ❌ ANTES: Uma função fazia 2 coisas
RegistrarAsync() 
{
    // 1. Criar IdentityUser
    // 2. Criar Cliente
}

// ✅ DEPOIS: Cada função tem uma responsabilidade
RegistrarAsync()
{
    // 1. Criar APENAS IdentityUser
}

CompletarPerfilAsync()
{
    // 2. Criar Cliente
}
```

#### 2. Independência de Tipos de Usuários
```
IdentityUser (Autenticação)
├── Email + Senha (sempre)
└── Pode ser qualquer tipo de usuário

Tipos de Usuários (Futuro):
├── Cliente (tem perfil, endereço, CPF)
├── Gerenciador (tem permissões)
├── Administrador (acesso total)
├── Vendedor (tem loja)
└── etc...
```

#### 3. Fail-Fast Desacoplado
```csharp
// ❌ ANTES
RegistrarAsync()
{
    CreateIdentityUser()  // ✅ OK
    CreateCliente()       // ❌ ERRO → HTTP 500 inteiro falha
}

// ✅ DEPOIS
RegistrarAsync()
{
    CreateIdentityUser()  // ✅ OK → HTTP 200
}
// Se depois falhar CompletarPerfilAsync(), só aquele endpoint falha
```

---

## 📝 Mudanças Realizadas

### Arquivo Modificado
**Localização:** `src\NexusEcommerce.Usuario.Infrastructure\Services\AutenticacaoService.cs`

### Método: `RegistrarAsync()`

#### Antes (❌ Acoplado)
```csharp
public async Task<RegistrarResponseDto> RegistrarAsync(string email, string senha)
{
    // 1. Validação
    // 2. Verificar unicidade
    // 3. Criar IdentityUser ✅
    
    // 4. Criar Cliente ❌ (Problema!)
    var novoCliente = new Cliente(
        identityId: novoUsuario.Id,
        nomeCompleto: email.Split('@')[0],
        cpf: "00000000191",  // ❌ CPF temporário causa erro
        email: email
    );
    
    // 5. Salvar
    context.Clientes.Add(novoCliente);
    await context.SaveChangesAsync();  // ❌ Pode falhar aqui
    
    // 6. Retornar
}
```

**Problemas:**
- ❌ Cria Cliente automaticamente
- ❌ CPF obrigatório (não faz sentido no registro)
- ❌ Email duplicado em duas tabelas
- ❌ Erro no banco quebra o registro

#### Depois (✅ Desacoplado)
```csharp
public async Task<RegistrarResponseDto> RegistrarAsync(string email, string senha)
{
    // 1. Validação ✅
    if (string.IsNullOrWhiteSpace(email))
        throw new ArgumentException("Email é obrigatório.");
    if (string.IsNullOrWhiteSpace(senha))
        throw new ArgumentException("Senha é obrigatória.");

    // 2. Verificar unicidade ✅
    var usuarioExistente = await userManager.FindByEmailAsync(email);
    if (usuarioExistente is not null)
        throw new ArgumentException("Email já cadastrado.");

    // 3. Criar APENAS IdentityUser ✅
    var novoUsuario = new IdentityUser
    {
        UserName = email,
        Email = email,
        EmailConfirmed = false
    };

    var resultadoIdentity = await userManager.CreateAsync(novoUsuario, senha);
    if (!resultadoIdentity.Succeeded)
    {
        var mensagensErro = string.Join(", ", 
            resultadoIdentity.Errors.Select(e => e.Description));
        throw new ArgumentException($"Erro ao criar usuário: {mensagensErro}");
    }

    // 4. Retornar sucesso ✅
    // Cliente será criado em outro endpoint
    return new RegistrarResponseDto(
        Mensagem: "Conta criada com sucesso! Agora complete seu perfil para começar."
    );
}
```

**Melhorias:**
- ✅ Apenas cria IdentityUser
- ✅ Sem dependência de Cliente
- ✅ Sem CPF obrigatório
- ✅ Mais rápido (menos operações de banco)
- ✅ Menos chances de erro

---

## 🔄 Novo Fluxo de Registro

### Etapa 1: Registrar (Endpoint Atual)
```
POST /api/auth/registrar
Body:
{
  "email": "usuario@exemplo.com",
  "senha": "Senha@123"
}

Response: HTTP 200 OK
{
  "mensagem": "Conta criada com sucesso! Agora complete seu perfil para começar."
}

Banco de Dados:
- ✅ AspNetUsers (novo usuário)
- ❌ Clientes (NÃO criado ainda)
```

### Etapa 2: Completar Perfil (Novo Endpoint - PASSO 16)
```
POST /api/auth/completar-perfil
Header: Authorization: Bearer <token>
Body:
{
  "nomeCompleto": "João Silva",
  "cpf": "12345678901",
  "cep": "01310100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "1000"
}

Response: HTTP 200 OK
{
  "mensagem": "Perfil completado com sucesso!"
}

Banco de Dados:
- ✅ AspNetUsers (já existe)
- ✅ Clientes (NOVO criado agora)
- ✅ RefreshTokens (se conectado)
```

### Etapa 3: Login
```
POST /api/auth/login
Body:
{
  "email": "usuario@exemplo.com",
  "senha": "Senha@123"
}

Response: HTTP 200 OK
{
  "accessToken": "eyJhbGc...",
  "refreshToken": "v/bKa5f...",
  "expiracaoAccessToken": "2026-04-14T10:30:00Z",
  "usuario": "João Silva",
  "role": "Cliente"
}
```

---

## 🏗️ Benefícios da Refatoração

### 1. Flexibilidade Arquitetural
```
Antes: Apenas Cliente
IdentityUser → Cliente (1:1 obrigatório)

Depois: Múltiplos tipos
IdentityUser → Cliente (1:0..1 opcional)
           ├─ Gerenciador
           ├─ Administrador
           ├─ Vendedor
           └─ etc...
```

### 2. Redução de Acoplamento
```
Antes:
Registro → Identidade + Cliente (acoplados)

Depois:
Registro → Identidade (simples)
Perfil → Cliente (independente)
```

### 3. Melhor Tratamento de Erros
```
Antes:
Erro em Cliente → Registro inteiro falha (HTTP 500)

Depois:
Erro em Identidade → Registro falha (HTTP 400)
Erro em Cliente → Perfil falha (HTTP 400), Identidade OK
```

### 4. Escalabilidade Futura
```
Suporta novos tipos de usuários:
- Admin Dashboard
- Vendedor Marketplace
- Gerenciador de Conteúdo
- etc...

Cada tipo com suas próprias entidades e fluxos
```

---

## 📊 Comparação Antes vs Depois

| Aspecto | Antes | Depois |
|---------|-------|--------|
| **Acoplamento** | Alto | Baixo |
| **Responsabilidades** | 2 (Identidade + Cliente) | 1 (Identidade) |
| **Tipos de Usuários** | Apenas Cliente | Qualquer tipo |
| **CPF Obrigatório** | Sim ❌ | Não ✅ |
| **Erros no Cliente** | Quebra Registro | Não afeta |
| **HTTP 500** | Possível | Improvável |
| **Velocidade** | Mais lenta | Mais rápida |
| **Manutenibilidade** | Difícil | Fácil |

---

## 🧪 Testes Validação

### Teste 1: Registrar com Sucesso
```bash
POST /api/auth/registrar
{
  "email": "novo@exemplo.com",
  "senha": "Senha@123"
}

✅ Response: HTTP 200 OK
{
  "mensagem": "Conta criada com sucesso! Agora complete seu perfil para começar."
}

✅ Banco: IdentityUser criado (sem Cliente)
```

### Teste 2: Email Duplicado
```bash
POST /api/auth/registrar
{
  "email": "novo@exemplo.com",
  "senha": "Outra@123"
}

✅ Response: HTTP 400 Bad Request
{
  "erro": "Email já cadastrado."
}
```

### Teste 3: Validação
```bash
POST /api/auth/registrar
{
  "email": "invalido",
  "senha": "123"
}

✅ Response: HTTP 400 Bad Request
{
  "erro": {...}
}
```

---

## 🎯 Próximos Passos

### PASSO 16: Completar Perfil
```csharp
// Novo endpoint
POST /api/auth/completar-perfil

[Authorize]
public async Task<IActionResult> CompletarPerfil(
    [FromBody] CompletarPerfilInputModel model)
{
    var identityId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    
    var resultado = await autenticacaoService.CompletarPerfilAsync(
        identityId,
        model.NomeCompleto,
        model.Cpf,
        model.Cep,
        model.Logradouro,
        model.Bairro,
        model.Cidade,
        model.Estado,
        model.Numero);
    
    return Ok(resultado);
}
```

### Novo Método em AutenticacaoService
```csharp
public async Task<CompletarPerfilResponseDto> CompletarPerfilAsync(
    string identityId,
    string nomeCompleto,
    string cpf,
    string cep,
    string logradouro,
    string bairro,
    string cidade,
    string estado,
    string numero)
{
    // 1. Buscar IdentityUser
    // 2. Validar dados
    // 3. Criar Cliente
    // 4. Atribuir endereço
    // 5. Atribuir role
    // 6. Salvar
    // 7. Retornar sucesso
}
```

---

## ✨ Conclusão

### ✅ Refatoração Completa

A refatoração desacopla a **autenticação** (IdentityUser) da **entidade de negócio** (Cliente):

| Antes | Depois |
|-------|--------|
| ❌ Acoplado | ✅ Desacoplado |
| ❌ Apenas Cliente | ✅ Qualquer tipo |
| ❌ Erro 500 comum | ✅ Erros previsíveis |
| ❌ Inflexível | ✅ Flexível |

### 🎓 Padrões Aplicados

1. **Separation of Concerns** - Autenticação ≠ Negócio
2. **Single Responsibility** - Cada método uma coisa
3. **Open/Closed** - Aberto para novos tipos de usuários
4. **Dependency Inversion** - Interfaces claras

---

**Status:** ✅ PASSO 15 Refatorado com Sucesso  
**Próximo:** PASSO 16 - Completar Perfil do Usuário

