#!/bin/bash
# 🧪 Script de Testes - PASSO 15 Endpoint de Registr

# ⚙️ Configuração
BASE_URL="http://localhost:5003"
AUTH_ENDPOINT="$BASE_URL/api/auth"

# Cores para output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 1: Registro Bem-Sucedido
# ═══════════════════════════════════════════════════════════════════════════
echo -e "\n${BLUE}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}🧪 TESTE 1: Registro de Novo Usuário (Sucesso)${NC}"
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}\n"

echo -e "${YELLOW}📤 Enviando requisição...${NC}"
echo -e "POST ${GREEN}$AUTH_ENDPOINT/registrar${NC}\n"

RESPONSE1=$(curl -s -X POST "$AUTH_ENDPOINT/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "email":"teste.sucesso@exemplo.com",
    "senha":"Senha@123"
  }')

echo -e "Response:\n${GREEN}$RESPONSE1${NC}\n"

# Valida resposta
if echo "$RESPONSE1" | grep -q "Conta criada com sucesso"; then
  echo -e "${GREEN}✅ TESTE 1 PASSOU: Usuário registrado com sucesso${NC}\n"
else
  echo -e "${RED}❌ TESTE 1 FALHOU: Resposta inesperada${NC}\n"
fi

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 2: Email Duplicado
# ═══════════════════════════════════════════════════════════════════════════
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}🧪 TESTE 2: Tentativa de Registrar Email Duplicado${NC}"
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}\n"

echo -e "${YELLOW}📤 Enviando mesma requisição novamente (deve falhar)...${NC}"
echo -e "POST ${GREEN}$AUTH_ENDPOINT/registrar${NC}\n"

RESPONSE2=$(curl -s -X POST "$AUTH_ENDPOINT/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "email":"teste.sucesso@exemplo.com",
    "senha":"Senha@123"
  }')

echo -e "Response:\n${GREEN}$RESPONSE2${NC}\n"

# Valida resposta
if echo "$RESPONSE2" | grep -q "Email já cadastrado"; then
  echo -e "${GREEN}✅ TESTE 2 PASSOU: Email duplicado foi rejeitado${NC}\n"
else
  echo -e "${RED}❌ TESTE 2 FALHOU: Deveria rejeitar email duplicado${NC}\n"
fi

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 3: Validação de Senha Fraca
# ═══════════════════════════════════════════════════════════════════════════
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}🧪 TESTE 3: Validação de Senha Fraca (< 8 caracteres)${NC}"
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}\n"

echo -e "${YELLOW}📤 Enviando requisição com senha fraca...${NC}"
echo -e "POST ${GREEN}$AUTH_ENDPOINT/registrar${NC}\n"

RESPONSE3=$(curl -s -X POST "$AUTH_ENDPOINT/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "email":"teste.senha.fraca@exemplo.com",
    "senha":"123"
  }')

echo -e "Response:\n${GREEN}$RESPONSE3${NC}\n"

# Valida resposta
if echo "$RESPONSE3" | grep -q "mínimo.*caracteres\|A senha"; then
  echo -e "${GREEN}✅ TESTE 3 PASSOU: Senha fraca foi rejeitada${NC}\n"
else
  echo -e "${RED}❌ TESTE 3 FALHOU: Deveria rejeitar senha fraca${NC}\n"
fi

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 4: Validação de Email Inválido
# ═══════════════════════════════════════════════════════════════════════════
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}🧪 TESTE 4: Validação de Email Inválido${NC}"
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}\n"

echo -e "${YELLOW}📤 Enviando requisição com email inválido...${NC}"
echo -e "POST ${GREEN}$AUTH_ENDPOINT/registrar${NC}\n"

RESPONSE4=$(curl -s -X POST "$AUTH_ENDPOINT/registrar" \
  -H "Content-Type: application/json" \
  -d '{
    "email":"email.invalido.sem.arroba",
    "senha":"Senha@123"
  }')

echo -e "Response:\n${GREEN}$RESPONSE4${NC}\n"

# Valida resposta
if echo "$RESPONSE4" | grep -q "endereço de correio eletrônico válido\|Email.*inválid"; then
  echo -e "${GREEN}✅ TESTE 4 PASSOU: Email inválido foi rejeitado${NC}\n"
else
  echo -e "${RED}❌ TESTE 4 FALHOU: Deveria rejeitar email inválido${NC}\n"
fi

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 5: Login com Usuário Registrado
# ═══════════════════════════════════════════════════════════════════════════
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}🧪 TESTE 5: Login com Usuário Registrado (Fluxo Completo)${NC}"
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}\n"

# Primeiro, registra novo usuário
EMAIL_TESTE="teste.login.$(date +%s)@exemplo.com"
SENHA_TESTE="Senha@123"

echo -e "${YELLOW}📝 Criando novo usuário...${NC}"
RESPOSTA_REGISTRO=$(curl -s -X POST "$AUTH_ENDPOINT/registrar" \
  -H "Content-Type: application/json" \
  -d "{
    \"email\":\"$EMAIL_TESTE\",
    \"senha\":\"$SENHA_TESTE\"
  }")

echo -e "Registro Response:\n${GREEN}$RESPOSTA_REGISTRO${NC}\n"

# Agora tenta fazer login
echo -e "${YELLOW}📤 Tentando fazer login...${NC}"
echo -e "POST ${GREEN}$AUTH_ENDPOINT/login${NC}\n"

RESPONSE5=$(curl -s -X POST "$AUTH_ENDPOINT/login" \
  -H "Content-Type: application/json" \
  -d "{
    \"email\":\"$EMAIL_TESTE\",
    \"senha\":\"$SENHA_TESTE\"
  }")

echo -e "Login Response:\n${GREEN}$RESPONSE5${NC}\n"

# Valida resposta
if echo "$RESPONSE5" | grep -q "accessToken\|refreshToken"; then
  echo -e "${GREEN}✅ TESTE 5 PASSOU: Login bem-sucedido após registro${NC}\n"
else
  echo -e "${RED}❌ TESTE 5 FALHOU: Login deveria retornar tokens${NC}\n"
fi

# ═══════════════════════════════════════════════════════════════════════════
# 📊 SUMÁRIO DE TESTES
# ═══════════════════════════════════════════════════════════════════════════
echo -e "\n${BLUE}═══════════════════════════════════════════════════════════════${NC}"
echo -e "${BLUE}📊 SUMÁRIO DE TESTES${NC}"
echo -e "${BLUE}═══════════════════════════════════════════════════════════════${NC}\n"

echo -e "${GREEN}✅ Todos os testes completados!${NC}\n"
echo -e "${YELLOW}📝 Próximos passos:${NC}"
echo -e "  1. Verificar os dados registrados no banco de dados"
echo -e "  2. Validar que o CPF temporário 00000000191 foi criado"
echo -e "  3. Testar endpoint de 'Completar Perfil' (PASSO 16)"
echo -e "  4. Testar refresh token e token rotation"
echo -e "  5. Testar logout e revogação de tokens\n"

echo -e "${YELLOW}🔗 URLs para testes manuais em Postman/Insomnia:${NC}"
echo -e "  POST ${AUTH_ENDPOINT}/registrar"
echo -e "  POST ${AUTH_ENDPOINT}/login"
echo -e "  POST ${AUTH_ENDPOINT}/refresh-token"
echo -e "  POST ${AUTH_ENDPOINT}/logout"
echo -e "  GET  ${AUTH_ENDPOINT}/usuarios\n"
