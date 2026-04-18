# PASSO 11: Modificar ClienteConfiguration (Adicionar Role)

## 📋 Objetivo

Modificar a classe `ClienteConfiguration` para incluir a configuração da propriedade `Role` que foi adicionada ao Cliente no **PASSO 03**.

## 🎯 O que será realizado?

Modificar `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs` para:

### 1. **Adicionar Configuração da Propriedade Role**
```csharp
builder.Property(c => c.Role)
    .IsRequired()
    .HasDefaultValue(UserRole.Cliente)
    .HasConversion(
        v => v.ToString(),           // Enum → string (no banco)
        v => (UserRole)Enum.Parse(typeof(UserRole), v));  // string → Enum (na memória)
```

### 2. **Adicionar Índice em Role (opcional, para queries por role)**
```csharp
builder.HasIndex(c => c.Role)
    .HasDatabaseName("IX_Clientes_Role");
```

## 🔧 Conversão de Enum no EF Core

### O Problema
- `Role` é um `enum` (UserRole com valores: Cliente, Moderador, Administrador)
- Banco de dados não entende enum
- Precisa converter entre enum C# ↔ string no banco

### A Solução: HasConversion
```csharp
// Conversão simples (enum → string)
builder.Property(c => c.Role)
    .HasConversion(v => v.ToString());  // UserRole.Cliente → "Cliente"

// Conversão bidirecional (enum ↔ string)
builder.Property(c => c.Role)
    .HasConversion(
        v => v.ToString(),  // Ao salvar: enum → string
        v => (UserRole)Enum.Parse(typeof(UserRole), v));  // Ao ler: string → enum

// Conversão com valores numéricos
builder.Property(c => c.Role)
    .HasConversion(
        v => (int)v,  // UserRole.Cliente (0) → 0
        v => (UserRole)v);  // 0 → UserRole.Cliente
```

## 📊 Dados Armazenados no Banco

### Opção 1: String (Recomendado)
```sql
-- Banco armazena:
INSERT INTO Clientes (Id, NomeCompleto, Role) 
VALUES ('550e8400...', 'João Silva', 'Moderador');

-- Vantagem: legível, fácil de debugar
-- Desvantagem: ocupa mais espaço
```

### Opção 2: Numérico
```sql
-- Banco armazena:
INSERT INTO Clientes (Id, NomeCompleto, Role) 
VALUES ('550e8400...', 'João Silva', 1);  -- 1 = Moderador

-- Vantagem: menor espaço, mais rápido
-- Desvantagem: menos legível
```

## ✅ Checklist de Implementação

- [ ] Ler ClienteConfiguration.cs
- [ ] Verificar estrutura atual
- [ ] Adicionar configuração Property(c => c.Role)
  - [ ] IsRequired()
  - [ ] HasDefaultValue(UserRole.Cliente)
  - [ ] HasConversion() com mapeamento bidirecional
- [ ] Adicionar HasIndex(c => c.Role) (opcional)
- [ ] Adicionar comentários linha a linha
- [ ] Executar run_build()
- [ ] Prosseguir para PASSO 12

## 🔄 Sequência de Implementação

```
PASSO 10 ✅ (RefreshTokenConfiguration)
    ↓
PASSO 11 🔄 (ClienteConfiguration - Adicionar Role) ← AGORA
    ↓
PASSO 12 (AuthController com 5 endpoints)
    ↓
PASSO 13+ (Migrations, InputModels, etc)
```

---

**Status**: Pronto para implementação  
**Bloqueadores**: Nenhum  
**Próximo Passo**: Modificar ClienteConfiguration para adicionar Role
