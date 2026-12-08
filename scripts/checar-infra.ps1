# Checa PostgreSQL 18 (porta 5433) e RabbitMQ (5672 e painel 15672).
# A senha do postgres vem de PGPASSWORD (apenas na sessao).
$ErrorActionPreference = 'Continue'
$falhas = 0
$psql = Get-Command psql -ErrorAction SilentlyContinue
if (-not $psql) { $env:PATH += ';C:\Program Files\PostgreSQL\18\bin' }

function Resultado($ok, $nome, $diag) {
    if ($ok) { Write-Host "OK   $nome" }
    else { Write-Host "FALHA $nome -> $diag"; $script:falhas++ }
}

foreach ($p in 5433, 5672) {
    $r = Test-NetConnection localhost -Port $p -WarningAction SilentlyContinue
    Resultado $r.TcpTestSucceeded "TCP $p" "Test-NetConnection localhost -Port $p; netstat -ano | findstr :$p"
}

$http = $false
$fim = (Get-Date).AddSeconds(60)
while (-not $http -and (Get-Date) -lt $fim) {
    try { $http = (Invoke-WebRequest http://localhost:15672 -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 }
    catch { Start-Sleep -Seconds 3 }
}
Resultado $http 'HTTP 15672' 'rabbitmq-plugins list; rabbitmq-plugins enable rabbitmq_management; Get-Service RabbitMQ'

$sel = $false
$fim = (Get-Date).AddSeconds(30)
while (-not $sel -and (Get-Date) -lt $fim) {
    $saida = & psql -U postgres -p 5433 -h localhost -w -tAc 'SELECT 1' 2>&1
    if ("$saida".Trim() -eq '1') { $sel = $true } else { Start-Sleep -Seconds 3 }
}
Resultado $sel 'SELECT 1 (psql, ate 30 s)' 'defina $env:PGPASSWORD; psql -U postgres -p 5433 -h localhost -c "SELECT 1"; Get-Service postgresql*'

$pg = Get-Service 'postgresql-x64-18' -ErrorAction SilentlyContinue
Resultado ($pg -and $pg.Status -eq 'Running') 'Servico postgresql-x64-18' 'Get-Service postgresql*; Start-Service postgresql-x64-18'
$rb = Get-Service RabbitMQ -ErrorAction SilentlyContinue
Resultado ($rb -and $rb.Status -eq 'Running') 'Servico RabbitMQ' 'Get-Service RabbitMQ; Start-Service RabbitMQ'

if ($falhas -gt 0) { Write-Host "$falhas verificacao(oes) falharam."; exit 1 }
Write-Host 'Infraestrutura OK.'
