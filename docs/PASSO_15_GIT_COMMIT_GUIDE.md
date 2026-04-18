# PASSO 15 - Git Commit Guide

## 🔄 Como Fazer Commit das Mudanças

### 📋 Resumo das Mudanças

```
PASSO 15: Consolidação de Controllers de Autenticação
- ❌ Removido: ContaController.cs (duplicação)
- ✏️ Modificado: AuthController.cs (adicionado Registrar)
- ✏️ Modificado: IAutenticacaoService.cs (adicionado RegistrarAsync)
- ✏️ Modificado: AutenticacaoDtos.cs (adicionado RegistrarResponseDto)
- ✏️ Modificado: AutenticacaoService.cs (implementado RegistrarAsync)
```

---

## 🔨 Passos para Commit

### 1️⃣ Verificar Status

```bash
cd "G:\bkp 13-04-2026\Projeto Nexus"
git status
```

**Saída esperada:**
```
On branch Aula-02
Changes not staged for commit:
  deleted:    src/NexusEcommerce.Usuario.API/Controllers/ContaController.cs
  modified:   src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs
  modified:   src/NexusEcommerce.Usuario.Application/Interfaces/IAutenticacaoService.cs
  modified:   src/NexusEcommerce.Usuario.Application/DTOs/AutenticacaoDtos.cs
  modified:   src/NexusEcommerce.Usuario.Infrastructure/Services/AutenticacaoService.cs

Untracked files:
  PASSO_15_CONSOLIDACAO_AUTENTICACAO.md
  PASSO_15_RESUMO_IMPLEMENTACAO.md
  PASSO_15_GUIA_TESTES_COMPLETO.md
```

---

### 2️⃣ Verificar Diff

```bash
# Ver todas as mudanças
git diff --stat

# Ver mudanças específicas de um arquivo
git diff src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs
```

---

### 3️⃣ Adicionar Mudanças ao Stage

```bash
# Adicionar todos os arquivos
git add .

# Ou adicionar arquivos específicos
git add src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs
git add src/NexusEcommerce.Usuario.Application/Interfaces/IAutenticacaoService.cs
git add src/NexusEcommerce.Usuario.Application/DTOs/AutenticacaoDtos.cs
git add src/NexusEcommerce.Usuario.Infrastructure/Services/AutenticacaoService.cs
git add PASSO_15_*.md

# Confirmar que foi adicionado
git status
```

---

### 4️⃣ Fazer o Commit

```bash
# Commit simples
git commit -m "feat: PASSO 15 - Consolidação de Controllers de Autenticação

- Removido ContaController (duplicação com AuthController)
- Adicionado método Registrar() em AuthController
- Adicionado RegistrarAsync() em IAutenticacaoService
- Implementado RegistrarAsync() em AutenticacaoService
- Criado RegistrarResponseDto para resposta
- Documentação completa com XML comments
- Testes: verificar PASSO_15_GUIA_TESTES_COMPLETO.md"
```

**OU** (Commit mais detalhado):

```bash
git commit -m "feat: PASSO 15 - Consolidação de Controllers de Autenticação" -m "
## Mudanças Principais

### Removido
- ❌ src/NexusEcommerce.Usuario.API/Controllers/ContaController.cs
  Razão: Duplicação de lógica com AuthController

### Modificado

#### AuthController.cs
- ✅ Adicionado método Registrar() com decorador [HttpPost('registrar')]
- ✅ Adicionado [AllowAnonymous] para permitir registro sem autenticação
- ✅ Documentação completa em XML comments
- ✅ Tratamento de erros (ArgumentException)

#### IAutenticacaoService.cs
- ✅ Adicionado método RegistrarAsync(string email, string senha)
- ✅ Assinatura: Task<RegistrarResponseDto>
- ✅ Documentação com fluxo completo

#### AutenticacaoDtos.cs
- ✅ Adicionado record RegistrarResponseDto
- ✅ Propriedade: string Mensagem
- ✅ Documentação e exemplos

#### AutenticacaoService.cs
- ✅ Implementado RegistrarAsync() com 6 etapas:
  1. Validação de entrada
  2. Verificação de unicidade
  3. Criação no Identity (PBKDF2)
  4. Criação de Cliente (Role=Cliente)
  5. Persistência (SaveChangesAsync)
  6. Retorno de sucesso
- ✅ Tratamento de erros apropriado

### Benefícios

- ✅ Eliminada 100% da duplicação de código
- ✅ Padronização de endpoints (/api/auth/*)
- ✅ Auditoria integrada (IP, User-Agent)
- ✅ Segurança: PBKDF2, email único, validações
- ✅ Mantém compatibilidade backward (fácil migrar)

### Testes

- ✅ Compilação bem-sucedida
- ✅ Ver PASSO_15_GUIA_TESTES_COMPLETO.md para testes manuais
- ✅ Recomendado: rodar unit tests e integration tests

### Próximos Passos

- PASSO 16: Autenticação Social (OAuth)
- Adicionar 2FA (Two-Factor Authentication)
- Implementar rate limiting
"
```

---

### 5️⃣ Verificar o Commit

```bash
# Ver histórico
git log -1 --stat

# Ver conteúdo do commit
git show
```

**Saída esperada:**
```
commit a1b2c3d4e5f6g7h8i9j0k1l2m3n4o5p6q7r8s9t0 (HEAD -> Aula-02)
Author: Seu Nome <seu.email@example.com>
Date:   Wed Apr 13 10:30:00 2025 -0300

    feat: PASSO 15 - Consolidação de Controllers de Autenticação

 src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs           | +80
 src/NexusEcommerce.Usuario.API/Controllers/ContaController.cs          | -65
 src/NexusEcommerce.Usuario.Application/DTOs/AutenticacaoDtos.cs        | +50
 src/NexusEcommerce.Usuario.Application/Interfaces/IAutenticacaoService.cs | +120
 src/NexusEcommerce.Usuario.Infrastructure/Services/AutenticacaoService.cs | +70
 PASSO_15_CONSOLIDACAO_AUTENTICACAO.md                                  | +1
 PASSO_15_GUIA_TESTES_COMPLETO.md                                       | +1
 PASSO_15_RESUMO_IMPLEMENTACAO.md                                        | +1
 8 files changed, 258 insertions(+), 65 deletions(-)
```

---

### 6️⃣ Fazer Push para Remoto

```bash
# Push para a branch atual
git push origin Aula-02

# Push com tracking automático
git push -u origin Aula-02

# Verificar que foi para remoto
git log --oneline -1 origin/Aula-02
```

---

## 📝 Convenções de Commit (Commitizen)

### Formato Recomendado

```
<tipo>(<escopo>): <assunto>

<corpo>

<rodapé>
```

**Tipos:**
- `feat`: Nova funcionalidade
- `fix`: Correção de bug
- `docs`: Documentação
- `style`: Formatação de código (sem lógica)
- `refactor`: Refatoração de código
- `perf`: Melhorias de performance
- `test`: Testes
- `chore`: Tarefas (dependências, configuração)

**Escopo:**
- `auth`: Autenticação
- `api`: Controllers/API
- `service`: Serviços
- `db`: Banco de dados
- `config`: Configuração

**Exemplos:**

```bash
# Feats
git commit -m "feat(auth): adicionar endpoint POST /api/auth/registrar"
git commit -m "feat(auth): consolidar controllers de autenticação"

# Fixes
git commit -m "fix(auth): corrigir validação de email duplicado"

# Docs
git commit -m "docs(auth): adicionar guia de testes PASSO 15"

# Refactors
git commit -m "refactor(auth): mover lógica para serviço"
```

---

## 🔀 Branches e Merges

### Manter Atualizado com Main

```bash
# Buscar mudanças remotas
git fetch origin

# Ver branches disponíveis
git branch -a

# Atualizar Aula-02 a partir de main
git merge origin/main

# Resolver conflitos se houver
# Depois fazer commit do merge
git commit -m "merge: sincronizar Aula-02 com main"
```

---

## 🏷️ Tags (Opcional)

```bash
# Criar tag para marcar conclusão do PASSO 15
git tag -a v1.5.0 -m "PASSO 15 - Consolidação de Controllers"

# Enviar tag para remoto
git push origin v1.5.0

# Ver tags
git tag -l
```

---

## 📊 Workflow Completo do Terminal

```bash
# 1. Entrar na pasta do projeto
cd "G:\bkp 13-04-2026\Projeto Nexus"

# 2. Verificar status
git status

# 3. Adicionar mudanças
git add .

# 4. Verificar o que será commitado
git status

# 5. Fazer commit
git commit -m "feat(auth): PASSO 15 - Consolidação de Controllers"

# 6. Fazer push
git push origin Aula-02

# 7. Verificar no remoto
git log --oneline origin/Aula-02 -5
```

---

## 🔍 Verificações Pré-Commit

**Antes de fazer commit, verificar:**

```bash
# ✅ Compilação bem-sucedida
dotnet build
# Resultado esperado: "Compilação bem-sucedida"

# ✅ Sem erros de código
# Verificar em VS 2026: Error List (deve estar vazio)

# ✅ Testes passando
dotnet test
# Resultado esperado: "X test passed"

# ✅ Sem warnings
# Build output deve ser limpo

# ✅ Documentação atualizada
# Verificar se todos os arquivos .md estão corretos
```

---

## 📋 Checklist de Commit

```
☐ Código compila sem erros
☐ Sem warnings de compilação
☐ Testes unitários passando
☐ Documentação atualizada (.md files)
☐ XML comments adicionados
☐ Nomes de variáveis significativos
☐ Sem código comentado desnecessário
☐ Sem arquivos temporários
☐ Git status limpo
☐ Commit message descritiva
☐ Branch correta (Aula-02)
☐ Push realizado para remoto
```

---

## 🚀 Comandos Úteis

```bash
# Ver histórico completo
git log --oneline --graph --all

# Ver mudanças não commitadas
git diff

# Ver mudanças commitadas
git diff --cached

# Desfazer última mudança (antes de commit)
git reset HEAD -- <arquivo>

# Desfazer tudo (volta ao último commit)
git reset --hard HEAD

# Ver quem modificou cada linha
git blame src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs

# Ver commits de um arquivo específico
git log --oneline -- src/NexusEcommerce.Usuario.API/Controllers/AuthController.cs

# Buscar commits com palavra-chave
git log --grep="Registrar" --oneline
```

---

## ⚠️ Troubleshooting

### Erro: "merge conflict"

```bash
# 1. Ver conflitos
git status

# 2. Resolver manualmente (editar arquivos)

# 3. Marcar como resolvido
git add <arquivo-resolvido>

# 4. Completar merge
git commit -m "merge: resolver conflitos"
```

---

### Erro: "rejected... no changes added to commit"

```bash
# Solução: adicionar mudanças primeiro
git add .
git commit -m "sua mensagem"
```

---

### Erro: "fatal: The current branch Aula-02 has no upstream branch"

```bash
# Solução: fazer push com -u flag
git push -u origin Aula-02
```

---

## 📚 Recursos

- [Git Documentation](https://git-scm.com/doc)
- [GitHub Guides](https://guides.github.com/)
- [Conventional Commits](https://www.conventionalcommits.org/)
- [Pro Git Book](https://git-scm.com/book/en/v2)

---

**Git Guide - PASSO 15**  
*Aula: Backend Avançado - NexusEcommerce*  
*Data: 13/04/2025*
