# 🧪 Script de Testes - PASSO 15 Endpoint de Registro
# 📌 Usar este script em PowerShell para validar o endpoint

# ⚙️ Configuração
$BASE_URL = "http://localhost:5003"
$AUTH_ENDPOINT = "$BASE_URL/api/auth"

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 1: Registro Bem-Sucedido
# ═══════════════════════════════════════════════════════════════════════════
Write-Host ""
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "🧪 TESTE 1: Registro de Novo Usuário (Sucesso)" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "📤 Enviando requisição..." -ForegroundColor Yellow
Write-Host "POST $AUTH_ENDPOINT/registrar" -ForegroundColor Green
Write-Host ""

$body1 = @{
    email = "teste.sucesso@exemplo.com"
    senha = "Senha@123"
} | ConvertTo-Json

$response1 = Invoke-RestMethod -Uri "$AUTH_ENDPOINT/registrar" `
    -Method POST `
    -ContentType "application/json" `
    -Body $body1

Write-Host "Response:" -ForegroundColor Green
Write-Host ($response1 | ConvertTo-Json) -ForegroundColor Green
Write-Host ""

if ($response1.mensagem -match "sucesso") {
    Write-Host "✅ TESTE 1 PASSOU: Usuário registrado com sucesso" -ForegroundColor Green
    Write-Host ""
} else {
    Write-Host "❌ TESTE 1 FALHOU: Resposta inesperada" -ForegroundColor Red
    Write-Host ""
}

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 2: Email Duplicado
# ═══════════════════════════════════════════════════════════════════════════
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "🧪 TESTE 2: Tentativa de Registrar Email Duplicado" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "📤 Enviando mesma requisição novamente (deve falhar)..." -ForegroundColor Yellow
Write-Host "POST $AUTH_ENDPOINT/registrar" -ForegroundColor Green
Write-Host ""

$body2 = @{
    email = "teste.sucesso@exemplo.com"
    senha = "Senha@123"
} | ConvertTo-Json

try {
    $response2 = Invoke-RestMethod -Uri "$AUTH_ENDPOINT/registrar" `
        -Method POST `
        -ContentType "application/json" `
        -Body $body2
    
    Write-Host "Response:" -ForegroundColor Green
    Write-Host ($response2 | ConvertTo-Json) -ForegroundColor Green
    Write-Host ""
} catch {
    $response2 = $_.Exception.Response
    $stream = $response2.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($stream)
    $body = $reader.ReadToEnd()
    
    Write-Host "Response:" -ForegroundColor Green
    Write-Host $body -ForegroundColor Green
    Write-Host ""
    
    if ($body -match "Email já cadastrado") {
        Write-Host "✅ TESTE 2 PASSOU: Email duplicado foi rejeitado" -ForegroundColor Green
        Write-Host ""
    } else {
        Write-Host "❌ TESTE 2 FALHOU: Deveria rejeitar email duplicado" -ForegroundColor Red
        Write-Host ""
    }
}

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 3: Validação de Senha Fraca
# ═══════════════════════════════════════════════════════════════════════════
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "🧪 TESTE 3: Validação de Senha Fraca (< 8 caracteres)" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "📤 Enviando requisição com senha fraca..." -ForegroundColor Yellow
Write-Host "POST $AUTH_ENDPOINT/registrar" -ForegroundColor Green
Write-Host ""

$body3 = @{
    email = "teste.senha.fraca@exemplo.com"
    senha = "123"
} | ConvertTo-Json

try {
    $response3 = Invoke-RestMethod -Uri "$AUTH_ENDPOINT/registrar" `
        -Method POST `
        -ContentType "application/json" `
        -Body $body3
    
    Write-Host "Response:" -ForegroundColor Green
    Write-Host ($response3 | ConvertTo-Json) -ForegroundColor Green
    Write-Host ""
} catch {
    $response3 = $_.Exception.Response
    $stream = $response3.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($stream)
    $body = $reader.ReadToEnd()
    
    Write-Host "Response:" -ForegroundColor Green
    Write-Host $body -ForegroundColor Green
    Write-Host ""
    
    if ($body -match "mínimo" -or $body -match "8 caracteres") {
        Write-Host "✅ TESTE 3 PASSOU: Senha fraca foi rejeitada" -ForegroundColor Green
        Write-Host ""
    } else {
        Write-Host "❌ TESTE 3 FALHOU: Deveria rejeitar senha fraca" -ForegroundColor Red
        Write-Host ""
    }
}

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 4: Validação de Email Inválido
# ═══════════════════════════════════════════════════════════════════════════
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "🧪 TESTE 4: Validação de Email Inválido" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "📤 Enviando requisição com email inválido..." -ForegroundColor Yellow
Write-Host "POST $AUTH_ENDPOINT/registrar" -ForegroundColor Green
Write-Host ""

$body4 = @{
    email = "email.invalido.sem.arroba"
    senha = "Senha@123"
} | ConvertTo-Json

try {
    $response4 = Invoke-RestMethod -Uri "$AUTH_ENDPOINT/registrar" `
        -Method POST `
        -ContentType "application/json" `
        -Body $body4
    
    Write-Host "Response:" -ForegroundColor Green
    Write-Host ($response4 | ConvertTo-Json) -ForegroundColor Green
    Write-Host ""
} catch {
    $response4 = $_.Exception.Response
    $stream = $response4.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($stream)
    $body = $reader.ReadToEnd()
    
    Write-Host "Response:" -ForegroundColor Green
    Write-Host $body -ForegroundColor Green
    Write-Host ""
    
    if ($body -match "endereço" -or $body -match "Email") {
        Write-Host "✅ TESTE 4 PASSOU: Email inválido foi rejeitado" -ForegroundColor Green
        Write-Host ""
    } else {
        Write-Host "❌ TESTE 4 FALHOU: Deveria rejeitar email inválido" -ForegroundColor Red
        Write-Host ""
    }
}

# ═══════════════════════════════════════════════════════════════════════════
# 🧪 TESTE 5: Login com Usuário Registrado
# ═══════════════════════════════════════════════════════════════════════════
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "🧪 TESTE 5: Login com Usuário Registrado (Fluxo Completo)" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$timestamp = Get-Date -Format "yyyyMMddHHmmss"
$emailTeste = "teste.login.$timestamp@exemplo.com"
$senhaTeste = "Senha@123"

Write-Host "📝 Criando novo usuário: $emailTeste" -ForegroundColor Yellow

$bodyRegistro = @{
    email = $emailTeste
    senha = $senhaTeste
} | ConvertTo-Json

$respostaRegistro = Invoke-RestMethod -Uri "$AUTH_ENDPOINT/registrar" `
    -Method POST `
    -ContentType "application/json" `
    -Body $bodyRegistro

Write-Host "Registro Response:" -ForegroundColor Green
Write-Host ($respostaRegistro | ConvertTo-Json) -ForegroundColor Green
Write-Host ""

Write-Host "📤 Tentando fazer login..." -ForegroundColor Yellow
Write-Host "POST $AUTH_ENDPOINT/login" -ForegroundColor Green
Write-Host ""

$bodyLogin = @{
    email = $emailTeste
    senha = $senhaTeste
} | ConvertTo-Json

try {
    $response5 = Invoke-RestMethod -Uri "$AUTH_ENDPOINT/login" `
        -Method POST `
        -ContentType "application/json" `
        -Body $bodyLogin
    
    Write-Host "Login Response:" -ForegroundColor Green
    Write-Host ($response5 | ConvertTo-Json) -ForegroundColor Green
    Write-Host ""
    
    if ($response5.accessToken -and $response5.refreshToken) {
        Write-Host "✅ TESTE 5 PASSOU: Login bem-sucedido após registro" -ForegroundColor Green
        Write-Host ""
        Write-Host "📊 Informações do Usuário:" -ForegroundColor Yellow
        Write-Host "   Usuario: $($response5.usuario)" -ForegroundColor Gray
        Write-Host "   Role: $($response5.role)" -ForegroundColor Gray
        Write-Host "   AccessToken: $($response5.accessToken.Substring(0, 50))..." -ForegroundColor Gray
        Write-Host "   RefreshToken: $($response5.refreshToken.Substring(0, 20))..." -ForegroundColor Gray
        Write-Host ""
    } else {
        Write-Host "❌ TESTE 5 FALHOU: Login deveria retornar tokens" -ForegroundColor Red
        Write-Host ""
    }
} catch {
    Write-Host "❌ TESTE 5 FALHOU: Erro ao fazer login" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
}

# ═══════════════════════════════════════════════════════════════════════════
# 📊 SUMÁRIO DE TESTES
# ═══════════════════════════════════════════════════════════════════════════
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "📊 SUMÁRIO DE TESTES" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "✅ Todos os testes completados!" -ForegroundColor Green
Write-Host ""

Write-Host "📝 Próximos passos:" -ForegroundColor Yellow
Write-Host "  1. Verificar os dados registrados no banco de dados" -ForegroundColor Gray
Write-Host "  2. Validar que o CPF temporário 00000000191 foi criado" -ForegroundColor Gray
Write-Host "  3. Testar endpoint de 'Completar Perfil' (PASSO 16)" -ForegroundColor Gray
Write-Host "  4. Testar refresh token e token rotation" -ForegroundColor Gray
Write-Host "  5. Testar logout e revogação de tokens" -ForegroundColor Gray
Write-Host ""

Write-Host "🔗 URLs para testes manuais em Postman/Insomnia:" -ForegroundColor Yellow
Write-Host "   POST $AUTH_ENDPOINT/registrar" -ForegroundColor Gray
Write-Host "   POST $AUTH_ENDPOINT/login" -ForegroundColor Gray
Write-Host "   POST $AUTH_ENDPOINT/refresh-token" -ForegroundColor Gray
Write-Host "   POST $AUTH_ENDPOINT/logout" -ForegroundColor Gray
Write-Host "   GET  $AUTH_ENDPOINT/usuarios" -ForegroundColor Gray
Write-Host ""

Write-Host "✨ PASSO 15 - Consolidação de Autenticação: COMPLETO!" -ForegroundColor Green
Write-Host ""
