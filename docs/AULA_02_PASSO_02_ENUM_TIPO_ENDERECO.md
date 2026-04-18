# 🎯 PASSO 02: ENUM TIPO ENDEREÇO

## **🎯 Objetivo**

Criar um enum que define os **tipos de endereço** que um cliente pode ter (Residencial, Comercial, Outro).

---

## **📂 Arquivos a Criar**

```text
src/
└── NexusEcommerce.Usuario.Domain/
    └── Enums/
        └── TipoEndereco.cs  ✅ CRIAR
```

---

## **📚 Conceito: Classificação de Endereços**

Quando um cliente se registra, pode ter múltiplos endereços com diferentes finalidades:

- **Residencial**: Casa, apartamento - para receber compras em casa
- **Comercial**: Empresa, loja - para receber em ambiente comercial
- **Outro**: Qualquer outro tipo - flexibilidade

Usar um enum garante que apenas tipos válidos sejam armazenados.

---

## **🔍 Tipos de Endereço Disponíveis**

| **Tipo** | **Valor** | **Descrição** | **Uso** |
|----------|-----------|--------------|--------|
| **Residencial** | 0 | Casa/Apartamento | Entrega em casa |
| **Comercial** | 1 | Empresa/Loja | Entrega em trabalho |
| **Outro** | 2 | Qualquer outro endereço | Flexibilidade |

---

## **💡 Por que é Importante?**

1. **Categorização clara**: Saber o tipo de cada endereço
2. **Validações específicas**: Diferentes tipos podem ter regras diferentes
3. **UX melhorada**: Mostrar ícones diferentes por tipo na interface
4. **Relatórios**: Poder filtrar por tipo de endereço

---

## **✅ Resultado Esperado**

```csharp
// Exemplo de uso
var endereco = new Endereco
{
    Tipo = TipoEndereco.Residencial,
    Rua = "Rua Principal",
    // ...
};
```

---

## **📝 Verificação de Sucesso**

- ✅ Arquivo `TipoEndereco.cs` criado
- ✅ 3 valores definidos (Residencial, Comercial, Outro)
- ✅ Compilação sem erros
- ✅ Bem documentado com comentários

---

## **📄 Arquivo Completo: `TipoEndereco.cs`**

```csharp
namespace NexusEcommerce.Usuario.Domain.Enums;

/// <summary>
/// Define os tipos de endereço que um cliente pode ter.
/// 
/// Cada endereço é classificado por seu tipo, o que permite:
/// - Categorizar endereços de diferentes finalidades
/// - Aplicar validações específicas por tipo
/// - Melhorar a experiência do usuário (ícones, labels)
/// - Gerar relatórios por tipo de endereço
/// 
/// Um cliente pode ter múltiplos endereços de diferentes tipos.
/// </summary>
public enum TipoEndereco
{
    /// <summary>
    /// Valor: 0
    /// Endereço residencial (casa, apartamento).
    /// 
    /// Características:
    /// - Endereço pessoal, de moradia
    /// - Pode ter buzzer, apartamento, andar
    /// - Típico para entrega de compras pessoais
    /// - Um cliente pode ter apenas 1 endereço residencial principal
    /// 
    /// Validações aplicáveis:
    /// - Obrigatoriamente ter número e rua
    /// - Preferência de ter complemento (apt, bloco, etc)
    /// </summary>
    Residencial = 0,

    /// <summary>
    /// Valor: 1
    /// Endereço comercial (empresa, loja, escritório).
    /// 
    /// Características:
    /// - Endereço de trabalho ou negócio
    /// - Pode ter sala, andar, bloco
    /// - Ideal para entrega profissional
    /// - Um cliente pode ter múltiplos endereços comerciais
    /// 
    /// Validações aplicáveis:
    /// - Obrigatoriamente ter razão social ou nome da empresa
    /// - Pode ser diferente do nome pessoal
    /// - Horário de funcionamento relevante
    /// </summary>
    Comercial = 1,

    /// <summary>
    /// Valor: 2
    /// Outro tipo de endereço (flexibilidade).
    /// 
    /// Características:
    /// - Casa de parentes, amigos, etc
    /// - Escritório compartilhado
    /// - Qualquer outro tipo não classificado acima
    /// - Oferece flexibilidade ao sistema
    /// 
    /// Validações aplicáveis:
    /// - Menos restritivo que residencial/comercial
    /// - Deve ter descrição adicional
    /// </summary>
    Outro = 2
}
```

---

## **🔗 Próximos Passos**

Após este passo, iremos para **PASSO 03: Value Object CPF**, que encapsula a lógica de CPF.

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Data: 14/04/2026 | Status: ✅ PRONTO
