# 📋 PASSO 1: Definir Enums de Roles (Papéis de Usuário)

## 🎯 Objetivo

Criar uma estrutura de dados que define os **papéis (roles) que um usuário pode ter no sistema**. Isso permitirá controle de acesso baseado em roles (RBAC - Role Based Access Control).

---

## 📂 Arquivo a Criar

```
src/
└── NexusEcommerce.Usuario.Domain/
    └── Enums/
        └── UserRole.cs  ✅ CRIAR
```

---

## 📚 Conceito: O que é um Enum de Roles?

Um **enum** é uma forma de definir um conjunto **finito e pré-definido de valores** que uma variável pode assumir.

No nosso caso, em vez de armazenar roles como strings (ex: `"Cliente"`, `"Moderador"`), usamos um enum que oferece:

✅ **Type-safety**: O compilador garante que apenas valores válidos são usados  
✅ **Performance**: Armazenado como inteiro no banco de dados  
✅ **Intellisense**: Autocomplete no IDE  
✅ **Facilidade de refatoração**: Mudar em um lugar só  

---

## 🔍 Papel de Cada Role

| Role | Valor | Descrição | Permissões |
|------|-------|-----------|-----------|
| **Cliente** | 0 | Cliente padrão da plataforma | Visualizar próprio perfil |
| **Moderador** | 1 | Gerenciador de conteúdo e suporte | Listar usuários, aprovar contas |
| **Administrador** | 2 | Administrador do sistema | Acesso total, atribuir roles |

---

## 💡 Por que Começar com Isso?

1. **Dependência de todo o projeto**: Muitas camadas vão usar este enum
2. **Segurança**: Define a base do controle de acesso
3. **Simplicidade**: É bem pequeno e direto de implementar
4. **Sem dependências**: Não precisa de nenhuma outra estrutura

---

## ✅ Resultado Esperado

Após este passo, você poderá usar em qualquer lugar do código:

```csharp
// Exemplo de uso
var meuRole = UserRole.Moderador;

// Em uma condição
if (cliente.Role == UserRole.Administrador)
{
    // Permitir acesso
}

// Em um array/lista
var rolesPermitidos = new[] { UserRole.Administrador, UserRole.Moderador };
```

---

## 📝 Verificação de Sucesso

- ✅ Arquivo `UserRole.cs` criado no caminho correto
- ✅ Enum compilado sem erros
- ✅ Valores: 0 (Cliente), 1 (Moderador), 2 (Administrador)
- ✅ Código bem comentado

---

## 🔗 Próximos Passos

Após este passo, iremos para o **PASSO 2: Criar Entity RefreshToken**, que será armazenado no banco de dados.
