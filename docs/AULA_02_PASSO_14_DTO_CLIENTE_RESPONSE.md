# 🎯 PASSO 14: DTO ClienteResponse - Retorno de Dados do Cliente

## 🎯 Objetivo

Criar a classe `ClienteResponse` (Data Transfer Object) que encapsula os dados de um cliente para serem retornados via API. Esta DTO é usada em respostas `GET /clientes/{id}` e outros endpoints que retornam dados de cliente.

---

## 📂 Arquivos a Criar/Modificar

```text
src/
├── Application/
│   └── DTOs/
│       └── Cliente/
│           ├── ClienteResponse.cs        ← CRIAR (DTO de resposta)
│           ├── ClienteLista.cs           ← PASSO 15
│           ├── RegistrarClienteRequest.cs ← PASSO 16
│           └── AtualizarClienteRequest.cs ← PASSO 17
```

---

## 📚 Conceito

### O que é uma DTO?

Uma **Data Transfer Object (DTO)** é uma classe usada para transportar dados entre camadas sem expor a entidade de domínio:

```text
┌──────────────────────────────────────────┐
│   Cliente (Entidade de Domínio)          │
├──────────────────────────────────────────┤
│ - ClienteId (PK)                         │
│ - Email (Value Object)                   │
│ - Cpf (Value Object)                     │
│ - Role                                   │
│ - Enderecos (Coleção)                    │
│ - DataCriacao, DataUltimaAtualizacao     │
│ - Ativo (soft delete)                    │
│                                          │
│ + Métodos: Criar(), Atualizar(), etc     │
│ + Validações de domínio                  │
└──────────────────────────────────────────┘
            ↓ Mapeia para ↓
┌──────────────────────────────────────────┐
│   ClienteResponse (DTO)                  │
├──────────────────────────────────────────┤
│ - Id (public)                            │
│ - Email (string)                         │
│ - Cpf (string formatado)                 │
│ - Role (string)                          │
│ - DataCriacao (DateTime)                 │
│ - DataUltimaAtualizacao (DateTime)       │
│                                          │
│ + Sem lógica de negócio                  │
│ + Facilmente serializável JSON           │
│ + Apenas dados necessários ao cliente    │
└──────────────────────────────────────────┘
```

### Diferenças: DTO vs Entidade

| Aspecto | Entidade | DTO |
|---------|----------|-----|
| **Objetivo** | Lógica de negócio | Transportar dados |
| **Propriedades** | Privadas, com validação | Públicas, simples |
| **Value Objects** | Email, Cpf (objetos) | Email, Cpf (strings) |
| **Métodos** | Criar(), Atualizar(), etc | Nenhum (apenas dados) |
| **Relacionamentos** | Inclui coleções | Exclui ou simplifica |
| **Serialização** | Complexa | Simples JSON |

---

## 🔍 Detalhes

### ClienteResponse - Propriedades

```csharp
public class ClienteResponse
{
    public Guid Id { get; set; }
    public string Email { get; set; }
    public string Cpf { get; set; }                // Formatado: 123.456.789-00
    public string Role { get; set; }              // "Cliente", "Gerente", "Admin"
    public DateTime DataCriacao { get; set; }
    public DateTime DataUltimaAtualizacao { get; set; }
}
```

### Quando Usar ClienteResponse

```csharp
// GET /api/clientes/{id}
[HttpGet("{id}")]
public async Task<ActionResult<ClienteResponse>> GetById(Guid id)
{
    var cliente = await _repository.GetByIdAsync(id);
    var response = new ClienteResponse
    {
        Id = cliente.ClienteId,
        Email = cliente.Email.Valor,
        Cpf = cliente.Cpf.Formatado,
        Role = cliente.Role.ToString(),
        DataCriacao = cliente.DataCriacao,
        DataUltimaAtualizacao = cliente.DataUltimaAtualizacao
    };
    return Ok(response);
}

// Resposta JSON:
// {
//   "id": "550e8400-e29b-41d4-a716-446655440000",
//   "email": "joao@example.com",
//   "cpf": "123.456.789-00",
//   "role": "Cliente",
//   "dataCriacao": "2024-04-13T10:30:00Z",
//   "dataUltimaAtualizacao": "2024-04-13T10:30:00Z"
// }
```

### Mapping Automático (Futuro com AutoMapper)

```csharp
// Depois de implementar AutoMapper (futuro):
var response = _mapper.Map<ClienteResponse>(cliente);

// Em vez de:
var response = new ClienteResponse
{
    Id = cliente.ClienteId,
    Email = cliente.Email.Valor,
    // ... etc
};
```

---

## 💡 Por que?

1. **Segurança**: Não expõe estrutura interna das entidades
2. **Flexibilidade**: Pode retornar diferentes dados em diferentes endpoints
3. **Desempenho**: Retorna apenas dados necessários
4. **Separação**: Application Layer não expõe Domain Layer
5. **Versionamento**: Diferentes versões de API podem ter DTOs diferentes
6. **Testabilidade**: Fácil testar mapeamento de entidade para DTO

---

## ✅ Resultado Esperado

### Response HTTP GET

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "joao@example.com",
  "cpf": "123.456.789-00",
  "role": "Cliente",
  "dataCriacao": "2024-04-13T10:30:00Z",
  "dataUltimaAtualizacao": "2024-04-13T10:30:00Z"
}
```

### Verificação de Sucesso

- ✅ Arquivo `ClienteResponse.cs` criado em `Application/DTOs/Cliente/`
- ✅ Todas as propriedades são públicas (get/set)
- ✅ Tipos são simples (string, Guid, DateTime)
- ✅ Sem lógica de negócio
- ✅ Facilmente serializável para JSON
- ✅ Classe compila sem erros

---

## 📄 Arquivo Completo

### ClienteResponse.cs

```csharp
using System;

namespace NexusEcommerce.Application.DTOs.Cliente
{
    /// <summary>
    /// Data Transfer Object para resposta de Cliente
    /// Usado em endpoints GET para retornar dados de um cliente
    /// 
    /// Exemplo de uso:
    /// GET /api/clientes/550e8400-e29b-41d4-a716-446655440000
    /// Response 200 OK: ClienteResponse
    /// </summary>
    public class ClienteResponse
    {
        /// <summary>
        /// ID único do cliente (GUID)
        /// </summary>
        /// <example>550e8400-e29b-41d4-a716-446655440000</example>
        public Guid Id { get; set; }

        /// <summary>
        /// Email do cliente (normalizado, lowercase)
        /// </summary>
        /// <example>joao@example.com</example>
        public string Email { get; set; }

        /// <summary>
        /// CPF do cliente (formatado com pontos e hífen)
        /// </summary>
        /// <example>123.456.789-00</example>
        public string Cpf { get; set; }

        /// <summary>
        /// Papel/Role do usuário no sistema
        /// Valores possíveis: "Cliente", "Gerente", "Admin"
        /// </summary>
        /// <example>Cliente</example>
        public string Role { get; set; }

        /// <summary>
        /// Data e hora de criação do cliente (em UTC)
        /// </summary>
        /// <example>2024-04-13T10:30:00Z</example>
        public DateTime DataCriacao { get; set; }

        /// <summary>
        /// Data e hora da última atualização (em UTC)
        /// </summary>
        /// <example>2024-04-13T14:45:30Z</example>
        public DateTime DataUltimaAtualizacao { get; set; }
    }
}
```

---

## 🔗 Próximos Passos

### ➡️ PASSO 15: DTO ClienteLista

No próximo passo, criaremos `ClienteLista` - uma DTO simplificada para retornar listas de clientes em endpoints de listagem. Contém menos informações que `ClienteResponse` para melhor performance.

**Arquivo a Criar**: `AULA_02_PASSO_15_DTO_CLIENTE_LISTA.md`

---

**Desenvolvimento com ❤️ por Prof. Cristiano de Paula**  | Passo 14 de 29 | Status: ✅ PRONTO PARA IMPLEMENTAÇÃO

Próxima ação: Criar DTO para listagem simplificada.
