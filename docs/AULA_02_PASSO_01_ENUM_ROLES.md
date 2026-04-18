# 🎯 PASSO 01: ENUM ROLES (PAPÉIS DO SISTEMA)

## **🎯 Objetivo**

Criar uma estrutura de dados que define os **papéis (roles) que um usuário pode ter no sistema**. Isso permitirá controle de acesso baseado em roles (RBAC - Role Based Access Control).

---

## **📂 Arquivos a Criar**

```text
src/
└── NexusEcommerce.Usuario.Domain/
    └── Enums/
        └── Role.cs  ✅ CRIAR
```

---

## **📚 Conceito: O que é um Enum de Roles?**

Um **enum** é uma forma de definir um conjunto **finito e pré-definido de valores** que uma variável pode assumir.

No nosso caso, em vez de armazenar roles como strings (ex: `"Cliente"`, `"Moderador"`), usamos um enum que oferece:

✅ **Type-safety**: O compilador garante que apenas valores válidos são usados

✅ **Performance**: Armazenado como inteiro no banco de dados

✅ **Intellisense**: Autocomplete no IDE

✅ **Facilidade de refatoração**: Mudar em um lugar só

---

## **🔍 Papel de Cada Role**

| **Role** | **Valor** | **Descrição** | **Permissões** |
|----------|-----------|---------------|----------------|
| **Cliente** | 0 | Cliente padrão da plataforma | Visualizar próprio perfil, comprar |
| **Gerente** | 1 | Gerenciador de conteúdo e suporte | Listar usuários, gerenciar tickets |
| **Admin** | 2 | Administrador do sistema | Acesso total ao sistema |

---

## **💡 Por que Começar com Isso?**

1. **Dependência de todo o projeto**: Muitas camadas vão usar este enum
2. **Segurança**: Define a base do controle de acesso
3. **Simplicidade**: É bem pequeno e direto de implementar
4. **Sem dependências**: Não precisa de nenhuma outra estrutura

---

## **✅ Resultado Esperado**

Após este passo, você poderá usar em qualquer lugar do código:

```csharp
// Exemplo de uso
var meuRole = Role.Gerente;

// Em uma condição
if (cliente.Role == Role.Admin)
{
    // Permitir acesso
}

// Em um array/lista
var rolesPermitidos = new[] { Role.Admin, Role.Gerente };
```

---

## **📝 Verificação de Sucesso**

- ✅ Arquivo `Role.cs` criado no caminho correto
- ✅ Enum compilado sem erros
- ✅ Valores: 0 (Cliente), 1 (Gerente), 2 (Admin)
- ✅ Código bem comentado
- ✅ Sem warnings ao compilar

---

## **📄 Arquivo Completo: `Role.cs`**

```csharp
namespace NexusEcommerce.Usuario.Domain.Enums;

/// <summary>
/// Define os papéis (roles) disponíveis no sistema NexusEcommerce.
/// 
/// Um "role" é uma categoria que agrupa permissões. Cada usuário tem um único role,
/// que determina quais ações ele pode realizar no sistema (autorização).
/// 
/// Exemplo: um usuário com role "Admin" pode atribuir roles a outros usuários,
/// enquanto um "Cliente" comum não pode.
/// 
/// Benefícios de usar Enum em vez de strings:
/// - Type-safety: o compilador garante que apenas valores válidos são usados
/// - Performance: armazenado como número (0, 1, 2) no banco, não como string
/// - Intellisense: VS autocomplete sugere os valores disponíveis
/// - Refatoração segura: renomear valores em um lugar só
/// </summary>
public enum Role
{
    /// <summary>
    /// Valor: 0
    /// Cliente padrão da plataforma.
    /// 
    /// Permissões:
    /// - Visualizar próprio perfil
    /// - Editar próprio perfil
    /// - Comprar produtos
    /// - Ver histórico de pedidos
    /// 
    /// Este é o role padrão atribuído a todo novo usuário.
    /// Outros roles são atribuídos apenas por administradores.
    /// </summary>
    Cliente = 0,

    /// <summary>
    /// Valor: 1
    /// Gerenciador de conteúdo e suporte.
    /// 
    /// Permissões:
    /// - Todas as permissões de Cliente
    /// - Listar todos os usuários
    /// - Visualizar perfil de outros usuários
    /// - Gerenciar suporte/tickets
    /// - Moderar conteúdo gerado por usuários
    /// - Ver relatórios de atividades
    /// 
    /// Role intermediário entre Cliente e Admin.
    /// Típico para gerentes de comunidade, suporte técnico, etc.
    /// </summary>
    Gerente = 1,

    /// <summary>
    /// Valor: 2
    /// Administrador do sistema.
    /// 
    /// Permissões:
    /// - TODAS as permissões do sistema
    /// - Atribuir/remover roles de usuários
    /// - Gerenciar configurações do sistema
    /// - Acessar logs e auditoria
    /// - Gerenciar backup/restore
    /// - Criar outros administradores
    /// 
    /// Este é o papel mais privilegiado.
    /// Deve ser atribuído com muito cuidado a poucas pessoas.
    /// Qualquer ação de um administrador é crítica para o sistema.
    /// </summary>
    Admin = 2
}
```

---

## **🔗 Próximos Passos**

Após este passo, iremos para **PASSO 02: Enum TipoEndereco**, que define os tipos de endereço (Residencial, Comercial, etc).

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Data: 14/04/2026 | Status: ✅ PRONTO
