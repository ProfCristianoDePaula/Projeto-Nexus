# 📖 PASSO 20 - DTOs DE ENDERECO

## 🎯 Objetivo
Criar DTOs (Data Transfer Objects) para transferir dados de endereço entre as camadas da aplicação.

---

## 📋 Arquivo Criado

**Localização**: `src/NexusEcommerce.Usuario.Application/DTOs/EnderecoDtos.cs`

---

## 🔄 O que é DTO?

DTO = **Data Transfer Object**

```
Frontend                 API Layer          Application Layer      Database
  JSON ←───────────────→ InputModel ←──────→ DTO ←───────────────→ Entity
                         /ResponseDto       (Validação)             (BD)
```

**Regra de Ouro**: 
- Nunca envie a Entidade diretamente
- Use DTOs para controlar o que entra/sai

---

## 📦 DTOs Criados

### 1. Request DTOs (o que vem do cliente)

#### `CriarEnderecoRequestDto`
```csharp
public record CriarEnderecoRequestDto(
    int Tipo,                    // 0-4 (enum)
    string Cep,                  // "01310100"
    string Logradouro,           // "Avenida Paulista"
    string Bairro,               // "Bela Vista"
    string Cidade,               // "São Paulo"
    string Estado,               // "SP"
    string Numero,               // "100"
    string? Complemento = null,  // "Apto 42" (opcional)
    bool EhPrincipal = false     // (padrão: false)
);
```

**Uso**:
```csharp
// Frontend envia JSON:
{
  "tipo": 3,
  "cep": "01310100",
  "logradouro": "Avenida Paulista",
  "bairro": "Bela Vista",
  "cidade": "São Paulo",
  "estado": "SP",
  "numero": "100",
  "complemento": "Apto 42",
  "ehPrincipal": true
}

// Controller recebe como:
[HttpPost]
public async Task<IActionResult> CriarEndereco([FromBody] CriarEnderecoRequestDto request)
{
    // request.Tipo = 3
    // request.Cep = "01310100"
    // ...
}
```

#### `EditarEnderecoRequestDto`
```csharp
public record EditarEnderecoRequestDto(
    int Tipo,
    string Cep,
    string Logradouro,
    string Bairro,
    string Cidade,
    string Estado,
    string Numero,
    string? Complemento = null,
    bool EhPrincipal = false
);
```

**Diferença**: Mesmo formato, usado em PUT/PATCH

---

### 2. Response DTOs (o que retorna para o cliente)

#### `EnderecoResponseDto` (completo)
```csharp
public record EnderecoResponseDto(
    Guid Id,                          // ID do endereço
    Guid ClienteId,                   // ID do cliente
    int Tipo,                         // 0-4
    string TipoNome,                  // "Entrega" (para ler)
    string Cep,
    string Logradouro,
    string Bairro,
    string Cidade,
    string Estado,
    string Numero,
    string? Complemento,
    bool EhPrincipal,
    bool Ativo,                       // Soft delete
    DateTime DataCriacao,
    DateTime DataAtualizacao
);
```

**Usado em**: GET individual, POST (retorna criado), PUT (retorna editado)

#### `EnderecoListaDto` (simplificado)
```csharp
public record EnderecoListaDto(
    Guid Id,
    int Tipo,
    string TipoNome,                  // "Entrega"
    string Logradouro,
    string Numero,
    string Cidade,
    string Estado,
    bool EhPrincipal,
    DateTime DataCriacao
);
```

**Usado em**: Listas paginadas (menos dados, mais rápido)

#### `DeletarEnderecoResponseDto` (confirmação)
```csharp
public record DeletarEnderecoResponseDto(
    bool Sucesso,
    string Mensagem,
    DateTime DataDeleção
);
```

**Usado em**: DELETE (confirma sucesso)

---

## 🗂️ Arquivo de Paginação

**Localização**: `src/NexusEcommerce.Usuario.Application/DTOs/PaginationDtos.cs`

### `PaginatedResponse<T>` (genérico para qualquer tipo)

```csharp
public record PaginatedResponse<T>(
    IEnumerable<T> Items,      // Registros da página
    int TotalCount,            // Total no banco
    int PageNumber,            // Página atual
    int PageSize,              // Registros por página
    int TotalPages             // Total de páginas
) where T : class
{
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;
}
```

**Exemplo de uso**:
```csharp
// Listar clientes com paginação
var resultado = new PaginatedResponse<ClienteListaDto>(
    Items: new[] { cliente1, cliente2, ... },
    TotalCount: 150,
    PageNumber: 1,
    PageSize: 20,
    TotalPages: 8
);

// JSON retornado:
{
  "items": [ ... ],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 8,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

### `ClienteListaDto` (para listas de clientes)

```csharp
public record ClienteListaDto(
    Guid Id,
    string NomeCompleto,
    string Email,
    string CpfFormatado,
    string Role,
    bool Ativo,
    DateTime DataCriacao,
    DateTime DataAtualizacao
);
```

---

## 🔄 Fluxo de Dados Completo

### Criar Endereço
```
1. Frontend envia JSON
   {
     "tipo": 3,
     "cep": "01310100",
     ...
   }
   
2. Controller recebe CriarEnderecoRequestDto
   [HttpPost]
   public async Task Create([FromBody] CriarEnderecoRequestDto request)
   
3. Controller valida (ModelState)
   if (!ModelState.IsValid) return BadRequest(ModelState);
   
4. Controller mapeia para Entidade
   var endereco = new Endereco(
       clienteId,
       tipo: (TipoEndereco)request.Tipo,
       cep: request.Cep,
       ...
   );
   
5. Service persiste
   cliente.AdicionarEndereco(endereco);
   await context.SaveChangesAsync();
   
6. Mapeia para ResponseDto
   var response = endereco.Adapt<EnderecoResponseDto>();
   
7. Retorna JSON
   return Ok(response);
```

---

## 📊 Mappers (Mapster)

**Arquivo**: Deve estar configurado em `Program.cs`

```csharp
// Configurar Mapster
TypeAdapterConfig<Endereco, EnderecoResponseDto>
    .NewConfig()
    .Map(dest => dest.TipoNome, src => src.Tipo.ToString());

TypeAdapterConfig<Cliente, ClienteListaDto>
    .NewConfig()
    .Map(dest => dest.CpfFormatado, src => src.Cpf.Numero);
```

**Uso**:
```csharp
// Converter Entidade → DTO
var dto = endereco.Adapt<EnderecoResponseDto>();

// Converter Lista → Lista DTO
var dtos = enderecos.Adapt<List<EnderecoListaDto>>();
```

---

## ✅ Checklist de DTOs

- ✅ CriarEnderecoRequestDto (POST)
- ✅ EditarEnderecoRequestDto (PUT)
- ✅ EnderecoResponseDto (GET individual / POST / PUT)
- ✅ EnderecoListaDto (GET paginado)
- ✅ DeletarEnderecoResponseDto (DELETE)
- ✅ PaginatedResponse<T> (genérico)
- ✅ ClienteListaDto (para listas de clientes)

---

## 🚀 Próximos Passos (21-27)

**PASSO 21**: GET /api/clientes/{id}
**PASSO 22**: GET /api/clientes/email/{email}
**PASSO 23**: GET /api/clientes?page=1&pageSize=20
**PASSO 24**: PUT /api/clientes/{id}
**PASSO 25**: DELETE /api/clientes/{id}
**PASSO 26**: GET /api/clientes/buscar?termo=...
**PASSO 27**: CRUD de endereços

---

**Próximo**: PASSO 21 - Implementar endpoints no Controller
