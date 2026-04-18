# 🚀 Guia de Integração Frontend - Sistema de Cadastro com CEP

## 📱 Arquitetura de Fluxo

```
┌────────────────────────────────────────────────────────────────────┐
│                         FRONTEND FLOWCHART                         │
├────────────────────────────────────────────────────────────────────┤
│                                                                    │
│  START                                                            │
│    ↓                                                              │
│  ┌──────────────────────────────────────────────────────────┐    │
│  │ ETAPA 1: Registrar Conta                                │    │
│  │ - Email, Senha                                          │    │
│  │ - API: POST /api/auth/registrar                        │    │
│  │ - Salva: accessToken, refreshToken em localStorage    │    │
│  └────────┬─────────────────────────────────────────────────┘    │
│           ↓                                                        │
│  ┌──────────────────────────────────────────────────────────┐    │
│  │ ETAPA 2: Validar CEP (PASSO 16)                         │    │
│  │ - Input: CEP (8 dígitos)                                │    │
│  │ - API: POST /api/clientes/validar-cep                  │    │
│  │ - Recebe: PrecisaDadosManual flag                       │    │
│  └────┬───────────────────────────────┬──────────────────────┘   │
│       │                               │                          │
│       ↓ (true)                        ↓ (false)                  │
│  ┌─────────────────┐          ┌──────────────────┐              │
│  │ CEP Incompleto  │          │ CEP Completo     │              │
│  │ Mostrar:        │          │ Mostrar:         │              │
│  │ - Nome          │          │ - Nome           │              │
│  │ - CPF           │          │ - CPF            │              │
│  │ - CEP           │          │ - CEP            │              │
│  │ - Número        │          │ - Número         │              │
│  │ - RUA (manual)  │          │ (Rua pré-cheia)  │              │
│  │ - BAIRRO(man)   │          │ (Bairro pré-chia)│              │
│  │ - CIDADE(man)   │          │ (Cidade pré-chia)│              │
│  │ - UF(manual)    │          │ (UF pré-cheia)   │              │
│  └────────┬────────┘          └────────┬─────────┘              │
│           │                           │                         │
│           └───────────────┬───────────┘                         │
│                           ↓                                      │
│  ┌──────────────────────────────────────────────────────────┐   │
│  │ ETAPA 3: Completar Perfil (PASSO 17)                   │   │
│  │ - Validação Fast-Fail no Backend                        │   │
│  │ - Se PrecisaDadosManual=true: Exige dados manuais       │   │
│  │ - Se PrecisaDadosManual=false: Usa ViaCEP              │   │
│  │ - API: POST /api/clientes/completar-perfil             │   │
│  └────┬─────────────────────────────┬───────────────────────┘   │
│       │                             │                           │
│       ↓ (200 OK)                    ↓ (400 Bad Request)         │
│  ┌─────────────────┐           ┌─────────────────┐            │
│  │ ✅ SUCESSO      │           │ ❌ ERRO         │            │
│  │ - Cliente criado│           │ - Volta ao form │            │
│  │ - Redirect home │           │ - Mostrar erro  │            │
│  │ - Salva perfil  │           │ - Pedir dados   │            │
│  └─────────────────┘           └─────────────────┘            │
│                                                                 │
└────────────────────────────────────────────────────────────────┘
```

---

## 💻 Código de Exemplo - JavaScript/React

### 1. Hook: useViaCepValidation.ts

```typescript
import { useState } from 'react';

interface ValidarCepResponse {
  valido: boolean;
  cep: string;
  logradouro: string | null;
  bairro: string | null;
  localidade: string;
  uf: string;
  precisaDadosManual: boolean;
  mensagem: string | null;
}

interface UseViaCepValidationReturn {
  validando: boolean;
  erro: string | null;
  resultado: ValidarCepResponse | null;
  validarCep: (cep: string, token: string) => Promise<void>;
}

export function useViaCepValidation(): UseViaCepValidationReturn {
  const [validando, setValidando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [resultado, setResultado] = useState<ValidarCepResponse | null>(null);

  const validarCep = async (cep: string, token: string) => {
    setValidando(true);
    setErro(null);

    try {
      const response = await fetch('http://localhost:5000/api/clientes/validar-cep', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          // Não precisa de autenticação (AllowAnonymous)
        },
        body: JSON.stringify({ cep }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.erro || 'Erro ao validar CEP');
      }

      const data = await response.json() as ValidarCepResponse;
      setResultado(data);

    } catch (err) {
      const message = err instanceof Error ? err.message : 'Erro desconhecido';
      setErro(message);
      setResultado(null);
    } finally {
      setValidando(false);
    }
  };

  return { validando, erro, resultado, validarCep };
}
```

---

### 2. Hook: useCompletarPerfil.ts

```typescript
import { useState } from 'react';

interface CompletarPerfilPayload {
  nomeCompleto: string;
  cpf: string;
  cep: string;
  numeroEndereco: string;
  logradouro?: string | null;
  bairro?: string | null;
  localidade?: string | null;
  uf?: string | null;
}

interface CompletarPerfilResponse {
  mensagem: string;
  dados: {
    id: string;
    nomeCompleto: string;
    email: string;
    cpfFormatado: string;
    role: string;
  };
}

interface UseCompletarPerfilReturn {
  carregando: boolean;
  erro: string | null;
  sucesso: boolean;
  completarPerfil: (payload: CompletarPerfilPayload, token: string) => Promise<void>;
}

export function useCompletarPerfil(): UseCompletarPerfilReturn {
  const [carregando, setCarregando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [sucesso, setSucesso] = useState(false);

  const completarPerfil = async (payload: CompletarPerfilPayload, token: string) => {
    setCarregando(true);
    setErro(null);
    setSucesso(false);

    try {
      const response = await fetch('http://localhost:5000/api/clientes/completar-perfil', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${token}`,
        },
        body: JSON.stringify(payload),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.erro || 'Erro ao completar perfil');
      }

      const data = await response.json() as CompletarPerfilResponse;
      console.log('Perfil completado:', data);
      setSucesso(true);

    } catch (err) {
      const message = err instanceof Error ? err.message : 'Erro desconhecido';
      setErro(message);
    } finally {
      setCarregando(false);
    }
  };

  return { carregando, erro, sucesso, completarPerfil };
}
```

---

### 3. Component: CadastroFormulario.tsx

```typescript
import { useState, useEffect } from 'react';
import { useViaCepValidation } from './hooks/useViaCepValidation';
import { useCompletarPerfil } from './hooks/useCompletarPerfil';

interface FormData {
  nomeCompleto: string;
  cpf: string;
  cep: string;
  numeroEndereco: string;
  logradouro: string;
  bairro: string;
  localidade: string;
  uf: string;
}

export function CadastroFormulario({ token }: { token: string }) {
  const [formData, setFormData] = useState<FormData>({
    nomeCompleto: '',
    cpf: '',
    cep: '',
    numeroEndereco: '',
    logradouro: '',
    bairro: '',
    localidade: '',
    uf: '',
  });

  const [etapa, setEtapa] = useState(1); // 1=Registrado, 2=Validar CEP, 3=Completar Perfil
  const [cepValidado, setCepValidado] = useState(false);
  const [precisaDadosManual, setPrecisaDadosManual] = useState(false);

  const { validando: validandoCep, erro: erroCep, resultado: cepResultado, validarCep } = useViaCepValidation();
  const { carregando: salvando, erro: erroSalvar, sucesso, completarPerfil } = useCompletarPerfil();

  // ⚡ PASSO 16: Validar CEP
  const handleValidarCep = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!formData.cep) {
      alert('Informe um CEP');
      return;
    }

    await validarCep(formData.cep, token);
  };

  // Após validar CEP
  useEffect(() => {
    if (cepResultado) {
      setCepValidado(true);
      setPrecisaDadosManual(cepResultado.precisaDadosManual);

      // Pré-preencher dados retornados do ViaCEP
      setFormData(prev => ({
        ...prev,
        cep: cepResultado.cep,
        logradouro: cepResultado.logradouro || '',
        bairro: cepResultado.bairro || '',
        localidade: cepResultado.localidade,
        uf: cepResultado.uf,
      }));

      setEtapa(3); // Próxima etapa: completar perfil
    }
  }, [cepResultado]);

  // ⚡ PASSO 17: Completar Perfil (Fast-Fail no Backend)
  const handleCompletarPerfil = async (e: React.FormEvent) => {
    e.preventDefault();

    // Validação local rápida
    if (!formData.nomeCompleto || !formData.cpf) {
      alert('Preencha todos os campos obrigatórios');
      return;
    }

    // Se precisar dados manuais, validar localmente também
    if (precisaDadosManual) {
      if (!formData.logradouro || !formData.bairro || !formData.localidade || !formData.uf) {
        alert('CEP incompleto. Preencha todos os campos: rua, bairro, cidade, UF');
        return;
      }
    }

    // Chamar API (fast-fail também acontece no backend)
    await completarPerfil(
      {
        nomeCompleto: formData.nomeCompleto,
        cpf: formData.cpf,
        cep: formData.cep,
        numeroEndereco: formData.numeroEndereco,
        logradouro: precisaDadosManual ? formData.logradouro : undefined,
        bairro: precisaDadosManual ? formData.bairro : undefined,
        localidade: precisaDadosManual ? formData.localidade : undefined,
        uf: precisaDadosManual ? formData.uf : undefined,
      },
      token
    );
  };

  // ✅ Sucesso: Redirecionar
  useEffect(() => {
    if (sucesso) {
      alert('Perfil completado com sucesso!');
      // window.location.href = '/dashboard';
    }
  }, [sucesso]);

  return (
    <div className="cadastro-container">
      <h1>Completar Cadastro</h1>

      {/* ETAPA 2: Validar CEP */}
      {etapa <= 2 && (
        <form onSubmit={handleValidarCep} className="form-section">
          <h2>Etapa 2: Validar CEP</h2>

          <input
            type="text"
            placeholder="CEP (8 dígitos)"
            value={formData.cep}
            onChange={(e) => setFormData({ ...formData, cep: e.target.value })}
            disabled={validandoCep}
            maxLength={8}
          />

          <button type="submit" disabled={validandoCep}>
            {validandoCep ? 'Validando...' : 'Validar CEP'}
          </button>

          {erroCep && <p className="error">{erroCep}</p>}

          {cepResultado && (
            <div className="cep-resultado">
              {cepResultado.precisaDadosManual ? (
                <p className="warning">
                  ⚠️ CEP incompleto. Você precisará preencher: Rua, Bairro, Cidade e UF
                </p>
              ) : (
                <p className="success">
                  ✅ CEP válido! Dados serão preenchidos automaticamente.
                </p>
              )}
            </div>
          )}
        </form>
      )}

      {/* ETAPA 3: Completar Perfil */}
      {cepValidado && etapa >= 3 && (
        <form onSubmit={handleCompletarPerfil} className="form-section">
          <h2>Etapa 3: Completar Perfil</h2>

          {/* Campos Obrigatórios */}
          <input
            type="text"
            placeholder="Nome Completo"
            value={formData.nomeCompleto}
            onChange={(e) => setFormData({ ...formData, nomeCompleto: e.target.value })}
            required
          />

          <input
            type="text"
            placeholder="CPF (sem pontuação)"
            value={formData.cpf}
            onChange={(e) => setFormData({ ...formData, cpf: e.target.value })}
            required
            maxLength={11}
          />

          <input
            type="text"
            placeholder="CEP"
            value={formData.cep}
            disabled
            className="disabled"
          />

          <input
            type="text"
            placeholder="Número"
            value={formData.numeroEndereco}
            onChange={(e) => setFormData({ ...formData, numeroEndereco: e.target.value })}
            required
          />

          {/* Campos Condicionais (apenas se PrecisaDadosManual=true) */}
          {precisaDadosManual && (
            <>
              <input
                type="text"
                placeholder="Rua *"
                value={formData.logradouro}
                onChange={(e) => setFormData({ ...formData, logradouro: e.target.value })}
                required
              />

              <input
                type="text"
                placeholder="Bairro *"
                value={formData.bairro}
                onChange={(e) => setFormData({ ...formData, bairro: e.target.value })}
                required
              />

              <input
                type="text"
                placeholder="Cidade *"
                value={formData.localidade}
                onChange={(e) => setFormData({ ...formData, localidade: e.target.value })}
                required
              />

              <input
                type="text"
                placeholder="UF (2 letras) *"
                value={formData.uf}
                onChange={(e) => setFormData({ ...formData, uf: e.target.value.toUpperCase() })}
                required
                maxLength={2}
              />
            </>
          )}

          {/* Não preencher manualmente se CEP é completo */}
          {!precisaDadosManual && (
            <p className="info">
              ℹ️ Endereço preenchido automaticamente a partir do ViaCEP
            </p>
          )}

          <button type="submit" disabled={salvando}>
            {salvando ? 'Salvando...' : 'Completar Cadastro'}
          </button>

          {erroSalvar && <p className="error">{erroSalvar}</p>}
          {sucesso && <p className="success">✅ Perfil completado com sucesso!</p>}
        </form>
      )}
    </div>
  );
}
```

---

### 4. CSS Styling

```css
.cadastro-container {
  max-width: 600px;
  margin: 0 auto;
  padding: 20px;
  font-family: Arial, sans-serif;
}

.form-section {
  background: #f9f9f9;
  padding: 20px;
  border-radius: 8px;
  margin-bottom: 20px;
  border-left: 4px solid #007bff;
}

h2 {
  color: #333;
  margin-bottom: 15px;
}

input {
  display: block;
  width: 100%;
  padding: 10px;
  margin-bottom: 10px;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-size: 14px;
}

input:disabled,
input.disabled {
  background-color: #e9ecef;
  cursor: not-allowed;
  color: #666;
}

button {
  background-color: #007bff;
  color: white;
  padding: 10px 20px;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 14px;
  width: 100%;
}

button:hover:not(:disabled) {
  background-color: #0056b3;
}

button:disabled {
  background-color: #ccc;
  cursor: not-allowed;
}

.error {
  color: #dc3545;
  background-color: #f8d7da;
  padding: 10px;
  border-radius: 4px;
  margin-top: 10px;
  border-left: 4px solid #dc3545;
}

.success {
  color: #155724;
  background-color: #d4edda;
  padding: 10px;
  border-radius: 4px;
  margin-top: 10px;
  border-left: 4px solid #28a745;
}

.warning {
  color: #856404;
  background-color: #fff3cd;
  padding: 10px;
  border-radius: 4px;
  margin-top: 10px;
  border-left: 4px solid #ffc107;
}

.info {
  color: #004085;
  background-color: #d1ecf1;
  padding: 10px;
  border-radius: 4px;
  margin-top: 10px;
  border-left: 4px solid #17a2b8;
}

.cep-resultado {
  margin-top: 15px;
}
```

---

## 📋 Requisitos de Implementação Frontend

### Variáveis de Ambiente

```env
# .env.local
VITE_API_BASE_URL=http://localhost:5000
VITE_API_TIMEOUT=5000
```

### Dependências NPM

```bash
npm install axios react-hook-form zod
```

### Configuração TypeScript

```json
{
  "compilerOptions": {
    "target": "ES2020",
    "lib": ["ES2020", "DOM"],
    "jsx": "react-jsx",
    "strict": true,
    "esModuleInterop": true,
    "skipLibCheck": true,
    "forceConsistentCasingInFileNames": true
  }
}
```

---

## 🔍 Debugging - Console Logs Úteis

```typescript
// Quando validar CEP
console.log('CEP a validar:', cep);
console.log('Resposta ViaCEP:', cepResultado);
console.log('Precisa dados manual?', precisaDadosManual);

// Quando completar perfil
console.log('Payload enviado:', payload);
console.log('Token JWT:', token);

// Erros
console.error('Erro na validação:', erroCep);
console.error('Erro ao completar:', erroSalvar);
```

---

## ✅ Checklist de Testes

- [ ] CEP completo (01310100) - formulário com endereço pré-preenchido
- [ ] CEP incompleto (17200000) - formulário com campos manuais
- [ ] CEP inválido (1720000) - erro de formato
- [ ] CEP não encontrado (00000000) - erro 404
- [ ] Sem dados manuais para CEP incompleto - erro 400
- [ ] CPF já cadastrado - erro 409
- [ ] Tokens expirados - erro 401
- [ ] Sem internet - tratamento offline
- [ ] Requisição cancelada - cleanup corretamente

---

**Guia de Integração Frontend Finalizado** ✅
