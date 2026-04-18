# PASSO 11: Modificar ClienteConfiguration (Adicionar Role)

## 📋 Objetivo

Modificar a configuração EF Core existente `ClienteConfiguration` para incluir o mapeamento da propriedade `Role` que foi adicionada ao Cliente em PASSO 03.

## 🎯 O que será realizado?

Modificar `src/NexusEcommerce.Usuario.Infrastructure/Data/Configurations/ClienteConfiguration.cs` para:
- Configurar propriedade `Role` (enum UserRole)
- Converter enum para número no banco (0, 1, 2)
- Definir valor padrão (ClienteConfiguration)
- Adicionar comentários explicativos

## 📊 Configurações Necessárias

### Adicionar Propriedade Role

```csharp
// Configura propriedade Role
// UserRole é enum: Cliente (0), Moderador (1), Administrador (2)
// IsRequired(): obrigatório (sempre tem um role)
// HasDefaultValue(UserRole.Cliente): novo cliente começa como "Cliente"
// HasConversion: converte enum para int no banco (melhor performance)
builder.Property(c => c.Role)
    .IsRequired()
    .HasDefaultValue(UserRole.Cliente)
    .HasConversion<int>();  // Armazena como int (0, 1, 2)
```

### Schema SQL Resultante

```sql
-- Coluna adicionada a Cliente:
[Role] INT NOT NULL DEFAULT 0
-- 0 = Cliente (padrão)
-- 1 = Moderador
-- 2 = Administrador
```

## 🔄 Sequência de Implementação

```
PASSO 10 ✅ (RefreshTokenConfiguration)
    ↓
PASSO 11 🔄 (ClienteConfiguration - Adicionar Role) ← AGORA
    ↓
PASSO 12 (AuthController com 5 endpoints)
    ↓
PASSO 13+ (InputModels, Program.cs DI, Migrations, etc)
```

## ✅ Checklist de Implementação

- [ ] Ler ClienteConfiguration.cs atual
- [ ] Adicionar configuração para Property(Role)
  - [ ] IsRequired()
  - [ ] HasDefaultValue(UserRole.Cliente)
  - [ ] HasConversion<int>()
- [ ] Adicionar comentários explicativos
- [ ] Executar run_build()
- [ ] Prosseguir para PASSO 12

---

**Status**: Pronto para implementação  
**Bloqueadores**: Nenhum  
**Próximo Passo**: Modificar ClienteConfiguration.cs
