# 🎯 PASSO 06: ENTIDADE ENDERECO

## **🎯 Objetivo**

Criar a **Entidade Endereco** que representa um endereço de um cliente, com validações e relacionamento com a entidade Cliente.

---

## **📂 Arquivos a Criar**

```
src/
└── NexusEcommerce.Usuario.Domain/
    └── Entities/
        └── Endereco.cs  ✅ CRIAR
```

---

## **📚 Conceito: Relacionamento 1:N**

Um Cliente pode ter **múltiplos Endereços** (N), mas cada Endereço pertence a **um único Cliente** (1).

```
Cliente (1)
  └─ Endereco (N)
  └─ Endereco (N)
  └─ Endereco (N)
```

**Por que separar em entidade?**
- Um cliente pode ter endereço residencial, comercial, etc
- Cada endereço tem seu próprio ciclo de vida
- Facilita manutenção e deleção independente

---

## **🔍 Estrutura da Entidade Endereco**

| **Propriedade** | **Tipo** | **Descrição** |
|---|---|---|
| **EnderecoId** | Guid | ID único (chave primária) |
| **ClienteId** | Guid | FK (chave estrangeira) |
| **Tipo** | TipoEndereco | Residencial, Comercial, Outro |
| **Rua** | string | Nome da rua/avenida |
| **Numero** | string | Número do endereço |
| **Complemento** | string | Apt, bloco, suite, etc (opcional) |
| **Bairro** | string | Bairro |
| **Cidade** | string | Cidade |
| **Estado** | string | Estado (UF) |
| **CEP** | string | CEP (8 dígitos) |
| **Latitude** | decimal | Coordenada GPS (opcional) |
| **Longitude** | decimal | Coordenada GPS (opcional) |
| **DataCriacao** | DateTime | Quando foi criado |
| **DataUltimaAtualizacao** | DateTime | Quando foi atualizado |
| **Ativo** | bool | Soft delete flag |
| **Cliente** | Cliente | Referência para o Cliente |

---

## **💡 Por que Estruturar Assim?**

1. **Flexibilidade**: Cliente pode ter múltiplos endereços
2. **Integridade referencial**: Sempre terá um Cliente válido
3. **Auditoria**: Rastreamento completo
4. **Soft Delete**: Não remove fisicamente

---

## **✅ Resultado Esperado**

```csharp
// Criação
var endereco = new Endereco(
    clienteId: cliente.ClienteId,
    tipo: TipoEndereco.Residencial,
    rua: "Rua Principal",
    numero: "123",
    bairro: "Centro",
    cidade: "São Paulo",
    estado: "SP",
    cep: "01310100"
);

// Uso
Console.WriteLine(endereco.EnderecoId);    // Guid
Console.WriteLine(endereco.Tipo);          // Residencial
Console.WriteLine(endereco.CepFormatado);  // 01310-100
Console.WriteLine(endereco.Ativo);         // true

// Desativar
endereco.Desativar();
```

---

## **📝 Verificação de Sucesso**

- ✅ Arquivo `Endereco.cs` criado em `Entities/`
- ✅ Propriedades de endereço completas
- ✅ Relacionamento com Cliente
- ✅ Soft delete implementado
- ✅ Validações básicas
- ✅ Compilação sem erros

---

## **📄 Arquivo Completo: `Endereco.cs`**

```csharp
using NexusEcommerce.Usuario.Domain.Enums;

namespace NexusEcommerce.Usuario.Domain.Entities;

/// <summary>
/// Entidade que representa um Endereço de um Cliente.
/// 
/// Um cliente pode ter múltiplos endereços:
/// - Residencial: Casa onde mora
/// - Comercial: Empresa onde trabalha
/// - Outro: Qualquer outro tipo
/// 
/// Cada endereço tem:
/// - Ciclo de vida independente (criar, atualizar, deletar)
/// - Relacionamento com exatamente um Cliente
/// - Soft delete (não apaga, apenas marca como inativo)
/// - Rastreamento de auditoria (datas)
/// 
/// Propriedade de navegação:
/// - Cliente: referência ao Cliente que possui este endereço
/// </summary>
public class Endereco
{
    /// <summary>
    /// Identificador único do endereço (chave primária).
    /// </summary>
    public Guid EnderecoId { get; private init; }

    /// <summary>
    /// ID do cliente que possui este endereço (chave estrangeira).
    /// Sempre terá um valor, nunca nulo.
    /// </summary>
    public Guid ClienteId { get; private set; }

    /// <summary>
    /// Tipo de endereço (Residencial, Comercial, Outro).
    /// </summary>
    public TipoEndereco Tipo { get; private set; }

    /// <summary>
    /// Nome da rua/avenida.
    /// Ex: "Rua Principal", "Avenida Paulista"
    /// </summary>
    public string Rua { get; private set; }

    /// <summary>
    /// Número do imóvel.
    /// Pode ser numérico ou alfanumérico (ex: "123", "S/N", "123-A")
    /// </summary>
    public string Numero { get; private set; }

    /// <summary>
    /// Complemento do endereço (opcional).
    /// Ex: "Apto 42", "Bloco B", "Suite 300"
    /// </summary>
    public string Complemento { get; private set; }

    /// <summary>
    /// Bairro do endereço.
    /// Ex: "Centro", "Vila Mariana"
    /// </summary>
    public string Bairro { get; private set; }

    /// <summary>
    /// Cidade.
    /// Ex: "São Paulo", "Rio de Janeiro"
    /// </summary>
    public string Cidade { get; private set; }

    /// <summary>
    /// Estado/UF (Unidade Federativa).
    /// Apenas 2 caracteres: "SP", "RJ", "MG", etc
    /// </summary>
    public string Estado { get; private set; }

    /// <summary>
    /// CEP (Código de Endereçamento Postal).
    /// Armazenado sem formatação (8 dígitos): "01310100"
    /// Exibido com formatação: "01310-100"
    /// </summary>
    public string Cep { get; private set; }

    /// <summary>
    /// Latitude da coordenada GPS (opcional).
    /// Permite localizar endereço no mapa.
    /// Null se não preenchido.
    /// </summary>
    public decimal? Latitude { get; private set; }

    /// <summary>
    /// Longitude da coordenada GPS (opcional).
    /// Permite localizar endereço no mapa.
    /// Null se não preenchido.
    /// </summary>
    public decimal? Longitude { get; private set; }

    /// <summary>
    /// Data de criação do registro.
    /// </summary>
    public DateTime DataCriacao { get; private init; }

    /// <summary>
    /// Data da última atualização.
    /// </summary>
    public DateTime DataUltimaAtualizacao { get; private set; }

    /// <summary>
    /// Soft delete flag.
    /// true = ativo, false = deletado logicamente
    /// </summary>
    public bool Ativo { get; private set; }

    /// <summary>
    /// Referência ao Cliente que possui este endereço.
    /// Propriedade de navegação (lazy loading/eager loading).
    /// </summary>
    public virtual Cliente Cliente { get; private set; }

    /// <summary>
    /// Construtor privado.
    /// Use Endereco.Criar() para criar instâncias.
    /// </summary>
    private Endereco(
        Guid enderecoId,
        Guid clienteId,
        TipoEndereco tipo,
        string rua,
        string numero,
        string complemento,
        string bairro,
        string cidade,
        string estado,
        string cep,
        decimal? latitude,
        decimal? longitude,
        DateTime dataCriacao)
    {
        EnderecoId = enderecoId;
        ClienteId = clienteId;
        Tipo = tipo;
        Rua = rua;
        Numero = numero;
        Complemento = complemento;
        Bairro = bairro;
        Cidade = cidade;
        Estado = estado;
        Cep = cep;
        Latitude = latitude;
        Longitude = longitude;
        DataCriacao = dataCriacao;
        DataUltimaAtualizacao = dataCriacao;
        Ativo = true;
    }

    /// <summary>
    /// Factory method para criar um novo Endereco.
    /// 
    /// Validações:
    /// - ClienteId deve ser válido (não empty guid)
    /// - Rua, Numero, Bairro, Cidade, Estado, CEP são obrigatórios
    /// - Estado deve ter 2 caracteres
    /// - CEP deve ter 8 dígitos
    /// - Complemento é opcional
    /// </summary>
    public static Endereco Criar(
        Guid clienteId,
        TipoEndereco tipo,
        string rua,
        string numero,
        string bairro,
        string cidade,
        string estado,
        string cep,
        string complemento = null,
        decimal? latitude = null,
        decimal? longitude = null)
    {
        // Validações
        if (clienteId == Guid.Empty)
            throw new ArgumentException("ClienteId inválido", nameof(clienteId));

        if (string.IsNullOrWhiteSpace(rua))
            throw new ArgumentException("Rua é obrigatória", nameof(rua));

        if (string.IsNullOrWhiteSpace(numero))
            throw new ArgumentException("Número é obrigatório", nameof(numero));

        if (string.IsNullOrWhiteSpace(bairro))
            throw new ArgumentException("Bairro é obrigatório", nameof(bairro));

        if (string.IsNullOrWhiteSpace(cidade))
            throw new ArgumentException("Cidade é obrigatória", nameof(cidade));

        if (string.IsNullOrWhiteSpace(estado) || estado.Length != 2)
            throw new ArgumentException("Estado deve ter 2 caracteres (UF)", nameof(estado));

        if (string.IsNullOrWhiteSpace(cep) || cep.Length != 8 || !cep.All(char.IsDigit))
            throw new ArgumentException("CEP deve ter 8 dígitos", nameof(cep));

        // Cria instância
        return new Endereco(
            enderecoId: Guid.NewGuid(),
            clienteId: clienteId,
            tipo: tipo,
            rua: rua.Trim(),
            numero: numero.Trim(),
            complemento: complemento?.Trim(),
            bairro: bairro.Trim(),
            cidade: cidade.Trim(),
            estado: estado.ToUpper(),
            cep: cep,
            latitude: latitude,
            longitude: longitude,
            dataCriacao: DateTime.UtcNow
        );
    }

    /// <summary>
    /// Retorna o CEP formatado com hífen.
    /// "01310100" → "01310-100"
    /// </summary>
    public string CepFormatado => 
        $"{Cep.Substring(0, 5)}-{Cep.Substring(5, 3)}";

    /// <summary>
    /// Retorna o endereço completo em uma linha.
    /// "Rua Principal, 123, Apto 42, Centro, São Paulo, SP, 01310-100"
    /// </summary>
    public string EnderecoCompleto
    {
        get
        {
            var endereco = $"{Rua}, {Numero}";
            
            if (!string.IsNullOrEmpty(Complemento))
                endereco += $", {Complemento}";
            
            endereco += $", {Bairro}, {Cidade}, {Estado}, {CepFormatado}";
            
            return endereco;
        }
    }

    /// <summary>
    /// Atualiza o endereço.
    /// </summary>
    public void Atualizar(
        TipoEndereco tipo,
        string rua,
        string numero,
        string bairro,
        string cidade,
        string estado,
        string cep,
        string complemento = null,
        decimal? latitude = null,
        decimal? longitude = null)
    {
        if (string.IsNullOrWhiteSpace(rua))
            throw new ArgumentException("Rua é obrigatória", nameof(rua));

        if (string.IsNullOrWhiteSpace(numero))
            throw new ArgumentException("Número é obrigatório", nameof(numero));

        if (string.IsNullOrWhiteSpace(bairro))
            throw new ArgumentException("Bairro é obrigatório", nameof(bairro));

        if (string.IsNullOrWhiteSpace(cidade))
            throw new ArgumentException("Cidade é obrigatória", nameof(cidade));

        if (string.IsNullOrWhiteSpace(estado) || estado.Length != 2)
            throw new ArgumentException("Estado deve ter 2 caracteres", nameof(estado));

        if (string.IsNullOrWhiteSpace(cep) || cep.Length != 8 || !cep.All(char.IsDigit))
            throw new ArgumentException("CEP deve ter 8 dígitos", nameof(cep));

        Tipo = tipo;
        Rua = rua.Trim();
        Numero = numero.Trim();
        Complemento = complemento?.Trim();
        Bairro = bairro.Trim();
        Cidade = cidade.Trim();
        Estado = estado.ToUpper();
        Cep = cep;
        Latitude = latitude;
        Longitude = longitude;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Desativa o endereço (soft delete).
    /// </summary>
    public void Desativar()
    {
        Ativo = false;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Reativa um endereço desativado.
    /// </summary>
    public void Reativar()
    {
        Ativo = true;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    /// <summary>
    /// Define as coordenadas GPS do endereço.
    /// </summary>
    public void DefinirCoordenadas(decimal latitude, decimal longitude)
    {
        if (latitude < -90 || latitude > 90)
            throw new ArgumentException("Latitude deve estar entre -90 e 90", nameof(latitude));

        if (longitude < -180 || longitude > 180)
            throw new ArgumentException("Longitude deve estar entre -180 e 180", nameof(longitude));

        Latitude = latitude;
        Longitude = longitude;
        DataUltimaAtualizacao = DateTime.UtcNow;
    }
}
```

---

## **🔗 Próximos Passos**

Após este passo, iremos para **PASSO 07: Relacionamento 1:N**, que configura o relacionamento completo entre Cliente e Endereco.

**Desenvolvimento com ❤️** | Data: 14/04/2026 | Status: ✅ PRONTO
