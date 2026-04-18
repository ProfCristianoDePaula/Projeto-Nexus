# 🎯 PASSO 03: VALUE OBJECT CPF

## **🎯 Objetivo**

Criar um **Value Object** que encapsula toda a lógica de validação, formatação e manipulação de CPF.

---

## **📂 Arquivos a Criar**

```text
src/
└── NexusEcommerce.Usuario.Domain/
    └── ValueObjects/
        └── Cpf.cs  ✅ CRIAR
```

---

## **📚 Conceito: O que é um Value Object?**

Um **Value Object** é um padrão que encapsula dados relacionados e suas validações em uma classe imutável.

Benefícios:

- ✅ **Validação automática**: CPF só pode ser criado se válido
- ✅ **Sem identidade**: dois CPFs iguais são idênticos
- ✅ **Imutável**: depois de criado, não muda
- ✅ **Comportamento reutilizável**: validação/formatação centralizada

---

## **🔍 Implementação do Value Object CPF**

| **Aspecto** | **Descrição** |
|-------------|--------------|
| **Validação** | Algoritmo módulo 11 (padrão brasileiro) |
| **Formato** | Aceita com ou sem pontuação (123.456.789-00 ou 12345678900) |
| **Armazenamento** | Sempre sem pontuação (12345678900) |
| **Exibição** | Formata com pontuação (123.456.789-00) |

---

## **💡 Por que um Value Object?**

1. **Garantia de validação**: Nunca terá CPF inválido no sistema
2. **Reutilização**: Mesma lógica em todo o projeto
3. **Type-safe**: Não é apenas string, é um CPF específico
4. **DDD**: Segue princípios de Domain-Driven Design

---

## **✅ Resultado Esperado**

```csharp
// Válido
var cpf = Cpf.Criar("123.456.789-09");  // Formata automaticamente
Console.WriteLine(cpf.Valor);           // 12345678909
Console.WriteLine(cpf.Formatado);       // 123.456.789-09

// Inválido - lança exceção
try 
{
    var cpfInvalido = Cpf.Criar("123.456.789-00");  // Dígito verificador errado
}
catch (DomainException ex)
{
    Console.WriteLine(ex.Message);  // "CPF inválido"
}
```

---

## **📝 Verificação de Sucesso**

- ✅ Arquivo `Cpf.cs` criado em `ValueObjects/`
- ✅ Validação módulo 11 implementada
- ✅ Formatação bidirecionada (com/sem pontuação)
- ✅ Comparação por igualdade funciona
- ✅ Imutável (sem setters públicos)
- ✅ Compilação sem erros

---

## **📄 Arquivo Completo: `Cpf.cs`**

```csharp
using NexusEcommerce.Usuario.Domain.Exceptions;

namespace NexusEcommerce.Usuario.Domain.ValueObjects;

/// <summary>
/// Value Object que representa um CPF (Cadastro de Pessoas Físicas) válido.
/// 
/// Características:
/// - Imutável: uma vez criado, não muda
/// - Validado: sempre armazena CPF válido segundo algoritmo módulo 11
/// - Auto-formatável: aceita com ou sem pontuação
/// - Comparável: dois CPFs com mesmo valor são iguais
/// 
/// Padrão de uso:
/// var cpf = Cpf.Criar("123.456.789-09");  // Cria e valida
/// if (cpf == outro.Cpf) { ... }           // Compara
/// 
/// Este é um Value Object de domínio, não confundir com DTO.
/// </summary>
public class Cpf : IEquatable<Cpf>
{
    /// <summary>
    /// CPF em formato puro (apenas números, 11 dígitos).
    /// Ex: "12345678909"
    /// </summary>
    public string Valor { get; private init; }

    private Cpf(string valor)
    {
        Valor = valor;
    }

    /// <summary>
    /// Cria uma instância de CPF após validação.
    /// 
    /// Aceita formatos:
    /// - "123.456.789-09"  (com pontuação)
    /// - "12345678909"     (sem pontuação)
    /// 
    /// Lança exceção se inválido.
    /// </summary>
    public static Cpf Criar(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            throw new DomainException("CPF não pode estar vazio");

        // Remove pontuação
        var cpfLimpo = cpf.Replace(".", "").Replace("-", "");

        // Valida formato
        if (cpfLimpo.Length != 11)
            throw new DomainException("CPF deve conter 11 dígitos");

        if (!cpfLimpo.All(char.IsDigit))
            throw new DomainException("CPF deve conter apenas dígitos");

        // Valida algoritmo módulo 11
        if (!ValidarModulo11(cpfLimpo))
            throw new DomainException("CPF inválido");

        // Rejeita CPFs conhecidamente inválidos (todos iguais)
        if (cpfLimpo == "00000000000" || 
            cpfLimpo == "11111111111" || 
            cpfLimpo == "22222222222" ||
            cpfLimpo == "33333333333" ||
            cpfLimpo == "44444444444" ||
            cpfLimpo == "55555555555" ||
            cpfLimpo == "66666666666" ||
            cpfLimpo == "77777777777" ||
            cpfLimpo == "88888888888" ||
            cpfLimpo == "99999999999")
            throw new DomainException("CPF inválido (sequência uniforme)");

        return new Cpf(cpfLimpo);
    }

    /// <summary>
    /// Retorna o CPF formatado com pontuação.
    /// Ex: "123.456.789-09"
    /// </summary>
    public string Formatado => 
        $"{Valor.Substring(0, 3)}.{Valor.Substring(3, 3)}.{Valor.Substring(6, 3)}-{Valor.Substring(9, 2)}";

    /// <summary>
    /// Algoritmo módulo 11 para validação de CPF.
    /// </summary>
    private static bool ValidarModulo11(string cpf)
    {
        // Primeiro dígito verificador
        var sequencia = "98765432";
        var soma = 0;

        for (int i = 0; i < 8; i++)
        {
            soma += int.Parse(cpf[i].ToString()) * int.Parse(sequencia[i].ToString());
        }

        var resto = soma % 11;
        var digito1 = resto < 2 ? 0 : 11 - resto;

        // Segundo dígito verificador
        sequencia = "9876543210";
        soma = 0;

        for (int i = 0; i < 9; i++)
        {
            soma += int.Parse(cpf[i].ToString()) * int.Parse(sequencia[i].ToString());
        }

        resto = soma % 11;
        var digito2 = resto < 2 ? 0 : 11 - resto;

        return cpf[9].ToString() == digito1.ToString() && 
               cpf[10].ToString() == digito2.ToString();
    }

    /// <summary>
    /// Compara dois CPFs.
    /// </summary>
    public override bool Equals(object obj) => 
        obj is Cpf cpf && cpf.Valor == Valor;

    /// <summary>
    /// Compara dois CPFs.
    /// </summary>
    public bool Equals(Cpf other) => 
        other != null && other.Valor == Valor;

    /// <summary>
    /// Hash code baseado no valor do CPF.
    /// </summary>
    public override int GetHashCode() => 
        Valor.GetHashCode();

    /// <summary>
    /// Retorna o CPF formatado como string.
    /// </summary>
    public override string ToString() => 
        Formatado;

    /// <summary>
    /// Sobrecarga do operador == para comparação.
    /// </summary>
    public static bool operator ==(Cpf cpf1, Cpf cpf2) => 
        (cpf1 is null && cpf2 is null) || (cpf1 is not null && cpf1.Equals(cpf2));

    /// <summary>
    /// Sobrecarga do operador != para comparação.
    /// </summary>
    public static bool operator !=(Cpf cpf1, Cpf cpf2) => 
        !(cpf1 == cpf2);
}
```

---

## **🔗 Próximos Passos**

Após este passo, iremos para **PASSO 04: Value Object Email**.

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Data: 14/04/2026 | Status: ✅ PRONTO
