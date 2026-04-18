-- 📊 VERIFICAÇÃO DO BANCO DE DADOS APÓS PASSO 28
-- Database Migration: PASSO28_AddClienteAndEnderecoComplete
-- Data: 14/04/2026
-- Status: ✅ APLICADA COM SUCESSO

-- ============================================================
-- PARTE 1: Verificar Estrutura das Tabelas
-- ============================================================

-- 1.1: Verificar Tabela CLIENTES (alterada)
SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE,
    COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Clientes'
ORDER BY ORDINAL_POSITION;

-- Resultado esperado:
-- ├── Id: uniqueidentifier, NOT NULL
-- ├── IdentityId: varchar(450), NOT NULL
-- ├── NomeCompleto: varchar(150), NOT NULL
-- ├── Email: varchar(100), NOT NULL
-- ├── Cpf: varchar(11), NOT NULL
-- ├── Role: int, NOT NULL (default 0)
-- ├── Cep: varchar(9), NULL
-- ├── Logradouro: varchar(200), NULL
-- ├── Bairro: varchar(100), NULL
-- ├── Cidade: varchar(100), NULL
-- ├── Estado: varchar(2), NULL
-- ├── NumeroEndereco: varchar(10), NULL
-- ├── ✨ Ativo: bit, NOT NULL (default 1) ← NOVO
-- ├── ✨ DataCriacao: datetime2, NOT NULL (default GETUTCDATE()) ← NOVO
-- └── ✨ DataAtualizacao: datetime2, NOT NULL (default GETUTCDATE()) ← NOVO


-- 1.2: Verificar Tabela ENDERECOS (nova)
SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE,
    COLUMN_DEFAULT
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Enderecos'
ORDER BY ORDINAL_POSITION;

-- Resultado esperado:
-- ├── Id: uniqueidentifier, NOT NULL (PK)
-- ├── ClienteId: uniqueidentifier, NOT NULL (FK)
-- ├── Tipo: int, NOT NULL
-- ├── Cep: varchar(10), NOT NULL
-- ├── Logradouro: varchar(200), NOT NULL
-- ├── Bairro: varchar(100), NOT NULL
-- ├── Cidade: varchar(100), NOT NULL
-- ├── Estado: char(2), NOT NULL
-- ├── Numero: varchar(10), NOT NULL
-- ├── Complemento: varchar(100), NULL
-- ├── EhPrincipal: bit, NOT NULL (default 0)
-- ├── Ativo: bit, NOT NULL (default 1)
-- ├── DataCriacao: datetime2, NOT NULL (default GETUTCDATE())
-- └── DataAtualizacao: datetime2, NOT NULL (default GETUTCDATE())


-- ============================================================
-- PARTE 2: Verificar Relacionamentos (Foreign Keys)
-- ============================================================

-- 2.1: Listar todas as FKs
SELECT 
    CONSTRAINT_NAME,
    TABLE_NAME,
    COLUMN_NAME,
    REFERENCED_TABLE_NAME,
    REFERENCED_COLUMN_NAME
FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS rc
JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu 
    ON rc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
WHERE TABLE_NAME IN ('Enderecos', 'Clientes');

-- Resultado esperado:
-- ├── FK_Enderecos_Clientes_ClienteId
-- │   └── Enderecos.ClienteId → Clientes.Id
-- │   └── ON DELETE CASCADE


-- 2.2: Verificar constraint CASCADE
SELECT *
FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS
WHERE CONSTRAINT_NAME = 'FK_Enderecos_Clientes_ClienteId';

-- Resultado esperado:
-- DELETE_RULE: CASCADE (se deletar cliente, endereços também são deletados)


-- ============================================================
-- PARTE 3: Verificar Índices
-- ============================================================

-- 3.1: Listar índices da tabela Enderecos
SELECT 
    i.name AS INDEX_NAME,
    COL_NAME(ic.object_id, ic.column_id) AS COLUMN_NAME,
    i.is_unique,
    i.is_primary_key
FROM sys.indexes i
JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
WHERE OBJECT_NAME(i.object_id) = 'Enderecos'
ORDER BY i.name;

-- Resultado esperado:
-- ├── PK_Enderecos (Primary Key em Id)
-- ├── IX_Enderecos_ClienteId_Ativo (índice composto)
-- ├── IX_Enderecos_ClienteId_Principal (índice composto)
-- └── IX_Enderecos_ClienteId_Tipo (índice composto)


-- ============================================================
-- PARTE 4: Verificar Histórico de Migrations
-- ============================================================

-- 4.1: Ver migrations aplicadas
SELECT 
    MigrationId,
    ProductVersion,
    CAST(MigrationId AS VARCHAR(19)) AS 'Data/Hora'
FROM __EFMigrationsHistory
ORDER BY MigrationId;

-- Resultado esperado:
-- ├── 20260414054224_AULA02_InitialCreate (inicial)
-- └── 20260414165058_PASSO28_AddClienteAndEnderecoComplete (nova)


-- ============================================================
-- PARTE 5: Teste de Soft Delete (Query Filters)
-- ============================================================

-- 5.1: Inserir cliente de teste
INSERT INTO Clientes (Id, IdentityId, NomeCompleto, Email, Cpf, Role, Ativo)
VALUES 
    (NEWID(), 'test-identity-123', 'João Silva', 'joao@email.com', '12345678901', 0, 1);

-- 5.2: Consultar clientes ativos
-- Nota: Em produção, a query filter automaticamente filtra Ativo=true
-- Então essa query deveria trazer apenas clientes com Ativo=1
SELECT Id, NomeCompleto, Email, Ativo
FROM Clientes
WHERE Ativo = 1;

-- 5.3: Marcar cliente como deletado (soft delete)
UPDATE Clientes 
SET Ativo = 0 
WHERE NomeCompleto = 'João Silva';

-- 5.4: Verificar que foi "deletado"
SELECT Id, NomeCompleto, Email, Ativo
FROM Clientes
WHERE Ativo = 0;

-- 5.5: Limpar dados de teste
DELETE FROM Clientes WHERE NomeCompleto = 'João Silva';


-- ============================================================
-- PARTE 6: Verificar Defaults e Constraints
-- ============================================================

-- 6.1: Ver defaults das colunas
SELECT 
    COLUMN_NAME,
    COLUMN_DEFAULT,
    DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME IN ('Clientes', 'Enderecos')
AND COLUMN_DEFAULT IS NOT NULL
ORDER BY TABLE_NAME, ORDINAL_POSITION;

-- Resultado esperado:
-- Clientes:
-- ├── Role: (0) = UserRole.Cliente
-- ├── Ativo: (1) = true
-- ├── DataCriacao: GETUTCDATE()
-- └── DataAtualizacao: GETUTCDATE()
--
-- Enderecos:
-- ├── EhPrincipal: (0) = false
-- ├── Ativo: (1) = true
-- ├── DataCriacao: GETUTCDATE()
-- └── DataAtualizacao: GETUTCDATE()


-- ============================================================
-- RESUMO - CHECKLIST DE VERIFICAÇÃO
-- ============================================================

/*
✅ CHECKLIST FINAL (Execute isto para validar):

1. TABELA CLIENTES
   ✅ Tem campo Ativo (bit, default 1)
   ✅ Tem campo DataCriacao (datetime2, default GETUTCDATE())
   ✅ Tem campo DataAtualizacao (datetime2, default GETUTCDATE())
   ✅ Relacionamento com Enderecos via adição de Collection

2. TABELA ENDERECOS (NOVA)
   ✅ Criada com sucesso
   ✅ Campo Id: uniqueidentifier (PK)
   ✅ Campo ClienteId: uniqueidentifier (FK)
   ✅ Campo Tipo: int (enum)
   ✅ Campo Cep: varchar(10)
   ✅ Campo Logradouro: varchar(200)
   ✅ Campo Bairro: varchar(100)
   ✅ Campo Cidade: varchar(100)
   ✅ Campo Estado: char(2)
   ✅ Campo Numero: varchar(10)
   ✅ Campo Complemento: varchar(100) NULL
   ✅ Campo EhPrincipal: bit (default 0)
   ✅ Campo Ativo: bit (default 1)
   ✅ Campos de Auditoria: DataCriacao, DataAtualizacao

3. FOREIGN KEYS
   ✅ FK_Enderecos_Clientes_ClienteId criada
   ✅ DELETE BEHAVIOR: CASCADE (correto)
   ✅ Referencia Clientes.Id

4. ÍNDICES
   ✅ PK_Enderecos criado
   ✅ IX_Enderecos_ClienteId_Ativo criado
   ✅ IX_Enderecos_ClienteId_Principal criado
   ✅ IX_Enderecos_ClienteId_Tipo criado

5. MIGRATIONS
   ✅ AULA02_InitialCreate aplicada
   ✅ PASSO28_AddClienteAndEnderecoComplete aplicada
   ✅ Histórico em __EFMigrationsHistory

6. COMPATIBILIDADE
   ✅ Entity Framework Core 10.0.5
   ✅ SQL Server 2019+ compatible
   ✅ Soft Delete pattern implementado
   ✅ Query Filters aplicados

Se todos os itens estão ✅, o banco está pronto para testes! 🚀
*/
