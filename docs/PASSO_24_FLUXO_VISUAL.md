# PASSO 24 - Email Imutável | Diagrama de Fluxo

## 📊 Fluxo de Requisição: Antes vs Depois

---

## ❌ FLUXO ANTES (Inseguro)

```
┌─────────────────────────────────────────────────────────────────┐
│ CLIENT (Frontend/Mobile/Postman)                               │
└─────────────────────────────────────────────────────────────────┘
         │
         │ PUT /api/clientes/123
         │ {
         │   "nomeCompleto": "João Silva",
         │   "email": "novo@teste.com"
         │ }
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ DESSERIALIZAÇÃO (ASP.NET Core ModelBinder)                     │
├─────────────────────────────────────────────────────────────────┤
│ ✅ Cria objeto: EditarClienteRequestDto                        │
│    - NomeCompleto = "João Silva"                              │
│    - Email = "novo@teste.com"  ← ACEITO                       │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ CONTROLLER.Editar()                                             │
├─────────────────────────────────────────────────────────────────┤
│ if (request.NomeCompleto is null) → Bad Request ✅            │
│ if (request.Email is null) → Bad Request ✅                   │
│ if (!request.Email.Contains("@")) → Bad Request ✅            │
│                                                                 │
│ ✅ Passa para Service:                                          │
│   _clienteService.EditarAsync(                                │
│       id: 123,                                                 │
│       nomeCompleto: "João Silva",                            │
│       email: "novo@teste.com"  ← EMAIL PASSADO                │
│   )                                                            │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ CLIENTESERVICE.EditarAsync()                                   │
├─────────────────────────────────────────────────────────────────┤
│ var cliente = await context.Clientes                           │
│     .FirstOrDefaultAsync(c => c.Id == 123);                   │
│                                                                 │
│ ✅ Chama domínio:                                              │
│   cliente.Editar(                                             │
│       nomeCompleto: "João Silva",                            │
│       email: "novo@teste.com"  ← EMAIL PASSADO                │
│   )                                                            │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ DOMAIN: Cliente.Editar()                                        │
├─────────────────────────────────────────────────────────────────┤
│ if (!Ativo) throw Exception;                                   │
│ if (string.IsNullOrEmpty(nomeCompleto)) throw Exception;      │
│ if (!email.Contains("@")) throw Exception;                    │
│                                                                 │
│ ❌ ATUALIZA:                                                     │
│   NomeCompleto = "João Silva"  ← ALTERADO                     │
│   Email = "novo@teste.com"  ← ALTERADO (❌ INSEGURO!)         │
│   DataAtualizacao = DateTime.UtcNow                           │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ BANCO DE DADOS                                                  │
├─────────────────────────────────────────────────────────────────┤
│ UPDATE Clientes SET                                             │
│   NomeCompleto = 'João Silva',                                │
│   Email = 'novo@teste.com',  ← ❌ ALTERADO                    │
│   DataAtualizacao = '2026-04-13'                              │
│ WHERE Id = 123                                                 │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ RESPOSTA PARA CLIENT                                            │
├─────────────────────────────────────────────────────────────────┤
│ 200 OK                                                          │
│ {                                                               │
│   "id": "123",                                                 │
│   "nomeCompleto": "João Silva",                               │
│   "email": "novo@teste.com",  ← ❌ ALTERADO                   │
│   "cpfFormatado": "123.456.789-09",                           │
│   "role": "Cliente"                                           │
│ }                                                               │
│                                                                 │
│ ❌ PROBLEMA: Email foi alterado!                               │
│              Agora divergiu do JWT Token                       │
└─────────────────────────────────────────────────────────────────┘
```

**Problemas:**
- ❌ Email pode ser mudado
- ❌ Email diverge do JWT Token
- ❌ Risco de spoofing
- ❌ Inseguro

---

## ✅ FLUXO DEPOIS (Seguro)

```
┌─────────────────────────────────────────────────────────────────┐
│ CLIENT (Frontend/Mobile/Postman)                               │
└─────────────────────────────────────────────────────────────────┘
         │
         │ PUT /api/clientes/123
         │ {
         │   "nomeCompleto": "João Silva"
         │   /* email não mais no DTO */
         │ }
         │
         │ OU (email é ignorado)
         │ {
         │   "nomeCompleto": "João Silva",
         │   "email": "novo@teste.com"  ← SERÁ IGNORADO
         │ }
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ DESSERIALIZAÇÃO (ASP.NET Core ModelBinder)                     │
├─────────────────────────────────────────────────────────────────┤
│ ✅ Cria objeto: EditarClienteRequestDto                        │
│    - NomeCompleto = "João Silva"                              │
│    - Email = ??? ← NÃO EXISTE NO RECORD                       │
│                                                                 │
│ ℹ️ Se cliente enviou "email" no JSON:                         │
│    → Desserializador ignora campos não reconhecidos            │
│    → Sem erro, sem validação necessária                       │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ CONTROLLER.Editar()                                             │
├─────────────────────────────────────────────────────────────────┤
│ if (request.NomeCompleto is null) → Bad Request ✅            │
│ /* Email não validado - campo não existe */                   │
│                                                                 │
│ ✅ Passa para Service (SEM EMAIL):                              │
│   _clienteService.EditarAsync(                                │
│       id: 123,                                                 │
│       nomeCompleto: "João Silva"                             │
│       /* EMAIL NÃO PASSADO */                                 │
│   )                                                            │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ CLIENTESERVICE.EditarAsync()                                   │
├─────────────────────────────────────────────────────────────────┤
│ var cliente = await context.Clientes                           │
│     .FirstOrDefaultAsync(c => c.Id == 123);                   │
│                                                                 │
│ ✅ Chama domínio (SEM EMAIL):                                   │
│   cliente.Editar(                                             │
│       nomeCompleto: "João Silva"                             │
│       /* EMAIL NÃO PASSADO */                                 │
│   )                                                            │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ DOMAIN: Cliente.Editar()                                        │
├─────────────────────────────────────────────────────────────────┤
│ if (!Ativo) throw Exception;                                   │
│ if (string.IsNullOrEmpty(nomeCompleto)) throw Exception;      │
│ /* Email não validado - parâmetro não existe */               │
│                                                                 │
│ ✅ ATUALIZA APENAS NOME:                                        │
│   NomeCompleto = "João Silva"  ← ALTERADO ✅                  │
│   Email = "original@teste.com"  ← INALTERADO ✅               │
│   DataAtualizacao = DateTime.UtcNow                           │
│   /* Email nunca é tocado */                                  │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ BANCO DE DADOS                                                  │
├─────────────────────────────────────────────────────────────────┤
│ UPDATE Clientes SET                                             │
│   NomeCompleto = 'João Silva',                                │
│   /* Email não é atualizado */                                │
│   DataAtualizacao = '2026-04-13'                              │
│ WHERE Id = 123                                                 │
│                                                                 │
│ ✅ Email permanece: 'original@teste.com'                       │
└─────────────────────────────────────────────────────────────────┘
         │
         ↓
┌─────────────────────────────────────────────────────────────────┐
│ RESPOSTA PARA CLIENT                                            │
├─────────────────────────────────────────────────────────────────┤
│ 200 OK                                                          │
│ {                                                               │
│   "id": "123",                                                 │
│   "nomeCompleto": "João Silva",    ← ✅ ALTERADO              │
│   "email": "original@teste.com",   ← ✅ INALTERADO            │
│   "cpfFormatado": "123.456.789-09",                           │
│   "role": "Cliente"                                           │
│ }                                                               │
│                                                                 │
│ ✅ SUCESSO: Email não foi alterado!                            │
│             Sincronizado com JWT Token                        │
└─────────────────────────────────────────────────────────────────┘
```

**Benefícios:**
- ✅ Email nunca é alterado
- ✅ Email sempre sincronizado com JWT Token
- ✅ Sem risco de spoofing
- ✅ Seguro

---

## 🔄 Comparação: Camadas de Defesa

```
┌─────────────────┬──────────────────────┬──────────────────────┐
│ Camada          │ ANTES                │ DEPOIS               │
├─────────────────┼──────────────────────┼──────────────────────┤
│ DTO             │ ✅ Email aceito      │ ❌ Email não existe  │
│ Interface       │ ✅ Email parâmetro   │ ❌ Email não existe  │
│ Service         │ ✅ Email processado  │ ❌ Email ignorado    │
│ Controller      │ ✅ Email validado    │ ❌ Email não validado│
│ Domain          │ ✅ Email modificado  │ ❌ Email intocado    │
├─────────────────┼──────────────────────┼──────────────────────┤
│ RESULTADO       │ ❌ Email mutável     │ ✅ Email imutável    │
└─────────────────┴──────────────────────┴──────────────────────┘
```

---

## 📋 Matriz de Decisão: O Que Muda?

```
┌──────────────────────────┬──────────┬──────────┬──────────────┐
│ Ação                     │ Antes    │ Depois   │ Segurança    │
├──────────────────────────┼──────────┼──────────┼──────────────┤
│ Enviar nome válido       │ ✅ Altera │ ✅ Altera │ ✅ OK        │
│ Enviar email válido      │ ✅ Altera │ ⚠️ Ignora│ ✅ MELHOR    │
│ Enviar email inválido    │ ❌ Erro  │ ⚠️ Ignora│ ✅ MELHOR    │
│ Enviar email vazio       │ ❌ Erro  │ ⚠️ Ignora│ ✅ MELHOR    │
│ Não enviar email         │ ❌ Erro  │ ✅ OK    │ ✅ MELHOR    │
│ Não enviar nome          │ ❌ Erro  │ ❌ Erro  │ ✅ OK        │
└──────────────────────────┴──────────┴──────────┴──────────────┘
```

---

## 🔐 Sincronização JWT vs Database

### ❌ ANTES
```
Momento 1 (Registro):
┌──────────────────┐    ┌──────────────────┐
│   JWT Token      │    │   Database       │
│  email: a@b.com  │ ↔️ │  email: a@b.com  │ ✅ Sincronizado
└──────────────────┘    └──────────────────┘

Momento 2 (Cliente altera email via PUT):
┌──────────────────┐    ┌──────────────────┐
│   JWT Token      │    │   Database       │
│  email: a@b.com  │ ✗️ │  email: novo@c.cm│ ❌ DIVERGIU!
└──────────────────┘    └──────────────────┘

Problema: Token ainda fala a@b.com
         Mas database fala novo@c.cm
         Autenticação quebrada!
```

### ✅ DEPOIS
```
Momento 1 (Registro):
┌──────────────────┐    ┌──────────────────┐
│   JWT Token      │    │   Database       │
│  email: a@b.com  │ ↔️ │  email: a@b.com  │ ✅ Sincronizado
└──────────────────┘    └──────────────────┘

Momento 2 (Cliente tenta alterar email via PUT):
┌──────────────────┐    ┌──────────────────┐
│   JWT Token      │    │   Database       │
│  email: a@b.com  │ ↔️ │  email: a@b.com  │ ✅ SINCRONIZADO!
└──────────────────┘    └──────────────────┘

Email foi silenciosamente ignorado
Token e Database continuam sincronizados
Autenticação segura!
```

---

## 🎯 Impacto Visual: UI/UX

### ❌ ANTES
```html
<form>
  <input type="text" id="name" value="João" /> ✏️ Editável
  <input type="email" id="email" value="a@b.com" /> ✏️ Editável
  <button>Salvar</button> ← Pode alterar TUDO
</form>
```

### ✅ DEPOIS
```html
<form>
  <input type="text" id="name" value="João" /> ✏️ Editável
  <div id="email">a@b.com</div> 👀 Apenas exibição
  <button>Salvar</button> ← Só altera NOME
</form>

<!-- Opcional: Mostrar mensagem -->
<p style="color: gray">
  Email é imutável após criação. Para trocar email, 
  crie uma nova conta.
</p>
```

---

## 📊 Diagrama de Estado

```
┌─────────────────────────────┐
│  CLIENTE CRIADO             │
├─────────────────────────────┤
│ ID: 123                     │
│ Nome: João                  │
│ Email: a@b.com              │
│ CPF: 123.456.789-00         │
│ Status: Ativo               │
└─────────────────────────────┘
        │
        ├─► PUT /api/clientes/123 ← Tenta alterar nome + email
        │   { "nomeCompleto": "Silva", "email": "novo@b.com" }
        │
        ↓
┌─────────────────────────────┐
│  PROCESSAMENTO              │
├─────────────────────────────┤
│ 1. DTO ignora email        │
│ 2. Controller passa nome   │
│ 3. Service aplica nome     │
│ 4. Domain valida nome      │
│ 5. Email NÃO é tocado      │
└─────────────────────────────┘
        │
        ↓
┌─────────────────────────────┐
│  CLIENTE ATUALIZADO         │
├─────────────────────────────┤
│ ID: 123                     │
│ Nome: Silva  ← ✅ ALTERADO  │
│ Email: a@b.com ← ✅ IGUAL  │
│ CPF: 123.456.789-00         │
│ Status: Ativo               │
└─────────────────────────────┘
```

---

## ✅ Checklist de Comportamento

Teste cada cenário:

| Cenário | Request | Response | Status |
|---------|---------|----------|--------|
| Nome válido | `{"nomeCompleto":"Silva"}` | 200 OK, nome alterado | ✅ |
| Nome + email | `{"nomeCompleto":"Silva","email":"novo@b.com"}` | 200 OK, email ignorado | ✅ |
| Email inválido | `{"nomeCompleto":"Silva","email":"invalid"}` | 200 OK, email ignorado | ✅ |
| Email vazio | `{"nomeCompleto":"Silva","email":""}` | 200 OK, email ignorado | ✅ |
| Sem nome | `{}` | 400 Bad Request | ✅ |
| Só email | `{"email":"novo@b.com"}` | 400 Bad Request (sem nome) | ✅ |

---

**Criado:** 2026-04-13  
**Status:** ✅ Implementação Concluída  
**Próximo:** Testes em Postman
