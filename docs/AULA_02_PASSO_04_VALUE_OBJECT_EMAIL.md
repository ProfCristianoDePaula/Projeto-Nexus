# 🎯 PASSO 04: VALUE OBJECT EMAIL

## **🎯 Objetivo**

Criar um **Value Object** que encapsula toda a lógica de validação e normalização de Email.

---

## **📂 Arquivos a Criar**

```text
src/
└── NexusEcommerce.Usuario.Domain/
    └── ValueObjects/
        └── Email.cs  ✅ CRIAR
```

---

## **📚 Conceito: Value Object Email**

Similar ao CPF, o Email é outro Value Object que garante:

- ✅ **Validação**: Apenas emails válidos são aceitos
- ✅ **Normalização**: `JOAO@EXAMPLE.COM` vira `joao@example.com`
- ✅ **Imutabilidade**: Uma vez criado, não muda
- ✅ **Segurança**: Nunca terá email inválido no banco

---

## **🔍 Regras de Validação**

| **Regra** | **Descrição** |
|-----------|--------------|
| **Formato** | Deve ter @ e domínio válido (RFC 5322 simplificado) |
| **Comprimento** | Máximo 254 caracteres |
| **Normalização** | Sempre armazenado em minúsculas |
| **Unique** | Será único no banco (configurado no Entity) |

---

## **💡 Por que um Value Object?**

1. **Evita emails inválidos**: Sistema garante integridade
2. **Normalização automática**: Sem inconsistências (JOAO vs joao)
3. **Reutilizável**: Mesma validação em todo o projeto
4. **DDD compliant**: Follows Domain-Driven Design principles

---

## **✅ Resultado Esperado**

```csharp
// Válido e normalizado
var email = Email.Criar("JOAO.SILVA@EXAMPLE.COM");
Console.WriteLine(email.Valor);      // joao.silva@example.com
Console.WriteLine(email.Normalizado); // joao.silva@example.com

// Inválido - lança exceção
try 
{
    var emailInvalido = Email.Criar("nao-eh-email");
}
catch (DomainException ex)
{
    Console.WriteLine(ex.Message);  // "Email inválido"
}
```

---

## **📝 Verificação de Sucesso**

- ✅ Arquivo `Email.cs` criado em `ValueObjects/`
- ✅ Validação de formato implementada
- ✅ Normalização para minúsculas
- ✅ Limite de 254 caracteres
- ✅ Comparação por igualdade funciona
- ✅ Compilação sem erros

---

## **📄 Arquivo Completo: `Email.cs`**

```csharp
using System.Text.RegularExpressions;
using NexusEcommerce.Usuario.Domain.Exceptions;

namespace NexusEcommerce.Usuario.Domain.ValueObjects;

/// <summary>
/// Value Object que representa um Email válido e normalizado.
/// 
/// Características:
/// - Imutável: uma vez criado, não muda
/// - Validado: sempre armazena email válido
/// - Normalizado: sempre em minúsculas
/// - Comparável: dois emails iguais (case-insensitive) são equivalentes
/// 
/// Padrão de uso:
/// var email = Email.Criar("JOAO@EXAMPLE.COM");  // Normaliza automaticamente
/// var lower = email.Valor;                      // "joao@example.com"
/// 
/// A validação segue um padrão simplificado RFC 5322.
/// Para validações mais complexas, considere usar FluentValidation.
/// </summary>
public class Email : IEquatable<Email>
{
    private const string PatternEmail = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
    private const int ComprimentoMaximo = 254;

    /// <summary>
    /// Email em formato normalizado (minúsculas).
    /// Ex: "joao.silva@example.com"
    /// </summary>
    public string Valor { get; private init; }

    private Email(string valor)
    {
        Valor = valor;
    }

    /// <summary>
    /// Cria uma instância de Email após validação e normalização.
    /// 
    /// O email é automaticamente:
    /// - Convertido para minúsculas
    /// - Validado quanto ao formato
    /// - Validado quanto ao comprimento
    /// 
    /// Lança exceção se inválido.
    /// </summary>
    public static Email Criar(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email não pode estar vazio");

        // Normaliza (minúsculas e remove espaços)
        email = email.Trim().ToLower();

        // Valida comprimento
        if (email.Length > ComprimentoMaximo)
            throw new DomainException($"Email não pode exceder {ComprimentoMaximo} caracteres");

        // Valida formato com regex
        if (!Regex.IsMatch(email, PatternEmail))
            throw new DomainException("Email inválido");

        return new Email(email);
    }

    /// <summary>
    /// Retorna o email normalizado (minúsculas).
    /// </summary>
    public string Normalizado => Valor;

    /// <summary>
    /// Extrai o domínio do email.
    /// Ex: "joao@example.com" → "example.com"
    /// </summary>
    public string Dominio
    {
        get
        {
            var partes = Valor.Split('@');
            return partes.Length == 2 ? partes[1] : string.Empty;
        }
    }

    /// <summary>
    /// Extrai o local do email (parte antes do @).
    /// Ex: "joao@example.com" → "joao"
    /// </summary>
    public string Local
    {
        get
        {
            var partes = Valor.Split('@');
            return partes.Length == 2 ? partes[0] : string.Empty;
        }
    }

    /// <summary>
    /// Verifica se o email é de domínio fornecido.
    /// </summary>
    public bool PertenceAoDominio(string dominio)
    {
        return Dominio.Equals(dominio.ToLower(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Mascara o email para exibição (privacy).
    /// Ex: "joao.silva@example.com" → "j***@example.com"
    /// </summary>
    public string Mascarado
    {
        get
        {
            var local = Local;
            if (local.Length <= 1)
                return $"*@{Dominio}";

            var mascaraLocal = local[0] + new string('*', local.Length - 1);
            return $"{mascaraLocal}@{Dominio}";
        }
    }

    /// <summary>
    /// Compara dois emails.
    /// </summary>
    public override bool Equals(object obj) => 
        obj is Email email && email.Valor == Valor;

    /// <summary>
    /// Compara dois emails.
    /// </summary>
    public bool Equals(Email other) => 
        other != null && other.Valor == Valor;

    /// <summary>
    /// Hash code baseado no valor do email.
    /// </summary>
    public override int GetHashCode() => 
        Valor.GetHashCode();

    /// <summary>
    /// Retorna o email como string.
    /// </summary>
    public override string ToString() => 
        Valor;

    /// <summary>
    /// Sobrecarga do operador == para comparação.
    /// </summary>
    public static bool operator ==(Email email1, Email email2) => 
        (email1 is null && email2 is null) || (email1 is not null && email1.Equals(email2));

    /// <summary>
    /// Sobrecarga do operador != para comparação.
    /// </summary>
    public static bool operator !=(Email email1, Email email2) => 
        !(email1 == email2);
}
```

---

## **🔗 Próximos Passos**

Após este passo, iremos para **PASSO 05: Entidade Cliente Base**.

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Data: 14/04/2026 | Status: ✅ PRONTO
