<#
.SYNOPSIS
Verifica que o outbox do clientes-service guarda o ClienteCadastrado com o RabbitMQ parado.
.DESCRIPTION
1. Para o servico Windows RabbitMQ. Sem privilegio de administrador, o roteiro pausa e pede que
   voce rode 'Stop-Service RabbitMQ' em um PowerShell de administrador. Depois confirma que a
   porta 5672 deixou de responder.
2. Faz POST /api/v1/clientes (CPF novo e valido) e espera 201.
3. Consulta "OutboxMessage" no clientes_db via psql e espera 1 registro pendente.
4. Reinicia o RabbitMQ (mesma regra: automatico como administrador, senao pausa e pede
   'Start-Service RabbitMQ'), confirma a porta 5672 e mede o tempo ate a tabela ficar vazia
   (limite de 60 s).
5. Confere GET /api/v1/propostas/{clienteId} com status 200.
Pre-requisitos: PostgreSQL, clientes-service e propostas-service em execucao e o RabbitMQ Running.
Variaveis de ambiente: PGPASSWORD (senha do usuario do PostgreSQL). Nenhuma credencial fica no arquivo.
Ao terminar (mesmo com falha) o roteiro tenta deixar o RabbitMQ em Running.
#>
[CmdletBinding()]
param(
    [string] $ClientesUrl = 'http://localhost:5001',
    [string] $PropostasUrl = 'http://localhost:5015',
    [string] $Psql = 'C:\Program Files\PostgreSQL\18\bin\psql.exe',
    [string] $PgHost = 'localhost',
    [int] $PgPorta = 5433,
    [string] $PgUsuario = 'postgres',
    [string] $Banco = 'clientes_db',
    [string] $Servico = 'RabbitMQ',
    [int] $PortaBroker = 5672,
    [int] $LimiteEntregaSegundos = 60,
    # Se informado, em vez de Read-Host o roteiro espera este arquivo existir (e o apaga) para seguir.
    [string] $ArquivoConfirmacao
)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:PGPASSWORD)) {
    throw 'Defina a variavel de ambiente PGPASSWORD (senha do PostgreSQL).'
}
$ehAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)

function Test-Broker {
    try {
        $c = New-Object Net.Sockets.TcpClient
        $t = $c.BeginConnect('localhost', $PortaBroker, $null, $null)
        $aberta = $t.AsyncWaitHandle.WaitOne(1000) -and $c.Connected
        $c.Close()
        return $aberta
    } catch { return $false }
}
function Esperar-Broker([bool] $esperado, [int] $segundos) {
    $limite = (Get-Date).AddSeconds($segundos)
    while ((Test-Broker) -ne $esperado -and (Get-Date) -lt $limite) { Start-Sleep -Milliseconds 500 }
    return ((Test-Broker) -eq $esperado)
}
function Alterar-Servico([string] $acao) {
    $comando = "$acao-Service $Servico"
    if ($ehAdmin) {
        & "$acao-Service" -Name $Servico
    } else {
        Write-Host ''
        Write-Host "ACAO NECESSARIA: em um PowerShell de administrador, rode: $comando" -ForegroundColor Yellow
        if ($ArquivoConfirmacao) {
            while (-not (Test-Path $ArquivoConfirmacao)) { Start-Sleep -Milliseconds 500 }
            Remove-Item $ArquivoConfirmacao -Force
        } else {
            Read-Host 'Pressione Enter depois de executar'
        }
    }
}
function Novo-CpfValido {
    $d = 1..9 | ForEach-Object { Get-Random -Minimum 0 -Maximum 10 }
    if (($d | Select-Object -Unique).Count -eq 1) { $d[0] = ($d[0] + 1) % 10 }
    foreach ($tam in 9, 10) {
        $soma = 0
        for ($i = 0; $i -lt $tam; $i++) { $soma += $d[$i] * ($tam + 1 - $i) }
        $resto = ($soma * 10) % 11
        if ($resto -eq 10) { $resto = 0 }
        $d += $resto
    }
    $d -join ''
}
function Contar-Outbox {
    # O SQL entra pelo stdin para preservar as aspas duplas no Windows PowerShell 5.1.
    $saida = 'SELECT count(*) FROM "OutboxMessage";' | & $Psql -h $PgHost -p $PgPorta -U $PgUsuario -d $Banco -t -A
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao consultar OutboxMessage via psql.' }
    [int] ($saida | Select-Object -First 1).Trim()
}

$ok = $true
try {
    if (-not (Test-Broker)) { throw "O RabbitMQ ja esta parado (porta $PortaBroker). Inicie-o antes do roteiro." }
    if ((Contar-Outbox) -ne 0) { throw 'OutboxMessage nao esta vazia antes do teste. Aguarde a entrega e rode de novo.' }

    # Passo 1: parar o broker
    Alterar-Servico 'Stop'
    if (-not (Esperar-Broker $false 30)) { throw "A porta $PortaBroker ainda responde. O RabbitMQ nao parou." }
    Write-Host "RabbitMQ parado (porta $PortaBroker fechada)."

    # Passo 2: cadastrar cliente com broker parado
    $cpf = Novo-CpfValido
    $corpo = @{ nome = 'Cliente Outbox'; cpf = $cpf; email = 'outbox@exemplo.com' } | ConvertTo-Json
    $resp = Invoke-WebRequest -Method Post -Uri "$ClientesUrl/api/v1/clientes" -ContentType 'application/json' `
        -Body $corpo -UseBasicParsing
    $cliente = $resp.Content | ConvertFrom-Json
    Write-Host "POST /api/v1/clientes -> $($resp.StatusCode) (cliente $($cliente.id), CPF $cpf)"
    if ($resp.StatusCode -ne 201) { $ok = $false }

    # Passo 3: o evento deve estar pendente no outbox
    Start-Sleep -Seconds 3
    $pendentes = Contar-Outbox
    Write-Host "OutboxMessage com o broker parado: $pendentes registro(s)"
    if ($pendentes -ne 1) { $ok = $false }

    # Passo 4: religar e medir a entrega
    Alterar-Servico 'Start'
    if (-not (Esperar-Broker $true 60)) { throw "A porta $PortaBroker nao voltou a responder." }
    Write-Host "RabbitMQ no ar (porta $PortaBroker aberta)."
    $inicio = Get-Date
    do {
        Start-Sleep -Seconds 1
        $restantes = Contar-Outbox
    } while ($restantes -ne 0 -and ((Get-Date) - $inicio).TotalSeconds -lt $LimiteEntregaSegundos)
    $tempo = [math]::Round(((Get-Date) - $inicio).TotalSeconds, 1)
    $entregue = ($restantes -eq 0)
    Write-Host "Outbox vazia: $entregue em $tempo s (limite $LimiteEntregaSegundos s)"
    if (-not $entregue) { $ok = $false }

    # Passo 5: a proposta deve ter sido gerada pelo propostas-service
    $statusProposta = 0
    $limite = (Get-Date).AddSeconds(30)
    do {
        try {
            $r = Invoke-WebRequest -Uri "$PropostasUrl/api/v1/propostas/$($cliente.id)" -UseBasicParsing
            $statusProposta = [int] $r.StatusCode
        } catch {
            $statusProposta = if ($_.Exception.Response) { [int] $_.Exception.Response.StatusCode } else { 0 }
            Start-Sleep -Seconds 1
        }
    } while ($statusProposta -ne 200 -and (Get-Date) -lt $limite)
    Write-Host "GET /api/v1/propostas/$($cliente.id) -> $statusProposta"
    if ($statusProposta -ne 200) { $ok = $false }
} catch {
    Write-Host "ERRO: $($_.Exception.Message)" -ForegroundColor Red
    $ok = $false
} finally {
    if (-not (Test-Broker)) {
        Write-Host 'O RabbitMQ esta parado; religue-o.' -ForegroundColor Yellow
        Alterar-Servico 'Start'
    }
}
if ($ok) { Write-Host 'RESULTADO: OK'; exit 0 } else { Write-Host 'RESULTADO: FALHOU'; exit 1 }
