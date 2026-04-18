# PASSO 07: Adicionar Métodos Helper ao IClienteService

## 📋 Objetivo

Estender a interface `IClienteService` com dois métodos helper (`ObterPorIdentityIdAsync` e `ObterPorEmailAsync`) que serão essenciais para a `IAutenticacaoService` realizar operações de busca de clientes durante o fluxo de autenticação.

## 🎯 O que será realizado?

Modificaremos `src/NexusEcommerce.Usuario.Application/Interfaces/IClienteService.cs` para adicionar:

1. **`ObterPorIdentityIdAsync(string identityId)`** 
   - Busca um cliente pelo seu Identity ID (identificador do ASP.NET Identity)
   - Retorno: `Task<ClienteResponseDto?>` (nullable - retorna null se não encontrado)
   - Uso: Após login bem-sucedido, para recuperar dados do cliente
   - Uso: Na renovação de token, para validar e recuperar dados do cliente

2. **`ObterPorEmailAsync(string email)`**
   - Busca um cliente pelo seu email
   - Retorno: `Task<ClienteResponseDto?>` (nullable - retorna null se não encontrado)
   - Uso: Durante o login, para encontrar o cliente pelo email fornecido
   - Uso: Verificação de existência durante o cadastro

## 🔗 Dependências

- **Depende de**: `ClienteResponseDto` (já criado em PASSO 04)
- **Necessário para**: `IAutenticacaoService` (passo 09) poder encontrar clientes durante login e refresh
- **Padrão**: Métodos assincronos (Task-based) seguindo a arquitetura
- **Tipo Retorno**: Nullable (`?`) para indicar que pode não encontrar resultado

## 📐 Arquitetura & Design Decisions

### Por que adicionar esses métodos agora?

1. **Preparação para IAutenticacaoService**
   - O `IAutenticacaoService` precisa buscar clientes por IdentityId e Email
   - Melhor adicionar à interface antes de implementar o serviço
   - Segue o padrão de "Interface-First Development"

2. **Nomenclatura Consistente**
   - `ObterPorIdentityId` segue padrão `ObterPor<Campo>`
   - `ObterPor` é padrão em todo o projeto para busca por campo específico
   - Sem sufixo adicional - é o método principal de obtenção

3. **Nullable Pattern**
   - `ClienteResponseDto?` indica que pode retornar `null`
   - Permite diferenciar "não encontrado" de "erro" de forma elegante
   - Melhor que throwing exception para busca que pode legitimamente não encontrar

4. **Task-Based Async**
   - Compatível com banco de dados assincronamente
   - Segue padrão EF Core 8+
   - Não bloqueia thread

## 💡 Implementação Futura (PASSO 08 - IClienteService Implementation)

Durante a implementação:

```csharp
// Pseudo-código do que será implementado
public async Task<ClienteResponseDto?> ObterPorIdentityIdAsync(string identityId)
{
    // 1. Consultar banco de dados por IdentityId
    // 2. Mapear Cliente para ClienteResponseDto com Mapster
    // 3. Retornar ou null se não encontrado
}

public async Task<ClienteResponseDto?> ObterPorEmailAsync(string email)
{
    // 1. Consultar banco de dados por Email (normalizado)
    // 2. Mapear Cliente para ClienteResponseDto com Mapster
    // 3. Retornar ou null se não encontrado
}
```

## 🧪 Testes (Considerações Futuras - PASSO 16)

- Testes de obtenção de cliente existente por IdentityId → sucesso
- Testes de busca de cliente inexistente por IdentityId → null
- Testes de obtenção de cliente existente por Email → sucesso
- Testes de busca de cliente inexistente por Email → null
- Testes de case-insensitive para Email (se aplicável)

## 📊 Impacto no Sistema

| Componente | Impacto | Motivo |
|-----------|--------|--------|
| IAutenticacaoService | 🟢 CRIADOR DE DEPENDÊNCIA | Precisa desses métodos para login/refresh |
| ClienteService (impl) | 🟡 FUTURO | Implementará esses métodos em PASSO 08 |
| AutenticacaoService (impl) | 🟡 FUTURO | Usará esses métodos em PASSO 09 |
| AuthController | 🟡 FUTURO | Beneficiado indiretamente via AutenticacaoService |
| Base de Dados | 🟢 SEM MUDANÇA | Apenas leitura de clientes existentes |

## ✅ Checklist de Implementação

- [ ] Ler e entender a estrutura atual de IClienteService
- [ ] Adicionar método `ObterPorIdentityIdAsync(string identityId)`
- [ ] Adicionar método `ObterPorEmailAsync(string email)`
- [ ] Manter documentação consistente (comentários em português)
- [ ] Verificar indentação e formatação (2 espaços)
- [ ] Executar `run_build()` para verificar compilação
- [ ] Confirmar que não há erros de compilação
- [ ] Prosseguir para PASSO 08

## 🔄 Sequência de Implementação

```
PASSO 06 ✅ (IAutenticacaoService)
    ↓
PASSO 07 🔄 (IClienteService Helpers) ← AGORA
    ↓
PASSO 08 (TokenService Implementation)
    ↓
PASSO 09 (AutenticacaoService Implementation)
    ↓
PASSO 10+ (DbContext, EF Configuration, Controller, etc)
```

---

**Status**: Pronto para implementação  
**Bloqueadores**: Nenhum  
**Próximo Passo**: Modificar arquivo IClienteService.cs
