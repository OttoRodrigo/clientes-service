<#
.SYNOPSIS
Checkpoint final ponta a ponta: cadastro de cliente ate a emissao dos cartoes.
.DESCRIPTION
1. POST /api/v1/clientes (clientes-service) com o CPF informado e espera 201.
2. A cada 2 s, por ate 30 s, consulta GET /api/v1/propostas/{id} (propostas-service) e
   GET /api/v1/cartoes/{id} (cartoes-service) ate a proposta e os cartoes esperados aparecerem.
3. Confere score, status, limite por cartao e quantidade de cartoes. Os valores esperados sao
   derivados do CPF pela mesma regra do provedor simulado (renda, tempo e atrasos) e das faixas
   de score. Para o CPF 52998224725: score 612, Aprovado, 5000.00, 2 cartoes.
Codigo de saida: 0 = aprovado; 1 = tempo esgotado ou resultado diferente do esperado; 2 = erro no POST.
Pre-requisitos: PostgreSQL, RabbitMQ e os tres servicos em execucao. O CPF nao pode estar cadastrado.
Nenhuma credencial e usada por este roteiro.
#>
[CmdletBinding()]
param(
    [string] $Cpf = '52998224725',
    [string] $Nome = 'Cliente Checkpoint Final',
    [string] $ClientesUrl = 'http://localhost:5001',
    [string] $PropostasUrl = 'http://localhost:5015',
    [string] $CartoesUrl = 'http://localhost:5003',
    [int] $LimiteSegundos = 30,
    [int] $IntervaloSegundos = 2
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

function Get-Esperado([string] $cpf) {
    $d = $cpf.ToCharArray() | ForEach-Object { [int][string]$_ }
    $soma = ($d | Measure-Object -Sum).Sum
    $renda = 1000 + $soma * 100
    $tempo = $d[9] * 12 + $d[10]
    $atrasos = $d[0] % 5
    $score = [Math]::Min([int][Math]::Floor($renda / 20), 500) + [Math]::Min($tempo * 3, 300) + (200 - $atrasos * 50)
    if ($score -le 100) { $status = 'Negado'; $limite = 0; $qtd = 0 }
    elseif ($score -le 500) { $status = 'Aprovado'; $limite = 1000; $qtd = 1 }
    else { $status = 'Aprovado'; $limite = 5000; $qtd = 2 }
    [pscustomobject]@{ Score = $score; Status = $status; Limite = [decimal]$limite; Quantidade = $qtd }
}

function Invoke-Get([string] $url) {
    try {
        $r = Invoke-WebRequest -Uri $url -Method Get -UseBasicParsing -TimeoutSec 10
        return [pscustomobject]@{ Status = [int]$r.StatusCode; Corpo = ($r.Content | ConvertFrom-Json) }
    } catch {
        $resp = $_.Exception.Response
        if ($resp) { return [pscustomobject]@{ Status = [int]$resp.StatusCode; Corpo = $null } }
        return [pscustomobject]@{ Status = 0; Corpo = $null }
    }
}

$esperado = Get-Esperado $Cpf
Write-Host "Esperado: score $($esperado.Score), $($esperado.Status), limite $($esperado.Limite), $($esperado.Quantidade) cartao(oes)."

$corpo = @{ nome = $Nome; cpf = $Cpf; email = "checkpoint.$Cpf@exemplo.com" } | ConvertTo-Json
try {
    $post = Invoke-WebRequest -Uri "$ClientesUrl/api/v1/clientes" -Method Post -Body $corpo `
        -ContentType 'application/json' -UseBasicParsing -TimeoutSec 15
} catch {
    $codigo = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
    Write-Host "FALHA: POST /api/v1/clientes retornou $codigo (esperado 201)." -ForegroundColor Red
    exit 2
}
if ([int]$post.StatusCode -ne 201) {
    Write-Host "FALHA: POST /api/v1/clientes retornou $($post.StatusCode) (esperado 201)." -ForegroundColor Red
    exit 2
}
$id = ($post.Content | ConvertFrom-Json).id
if (-not $id) { Write-Host 'FALHA: resposta do POST sem id.' -ForegroundColor Red; exit 2 }
Write-Host "Cliente cadastrado: $id"

$relogio = [Diagnostics.Stopwatch]::StartNew()
$proposta = $null; $cartoes = $null
while ($true) {
    $p = Invoke-Get "$PropostasUrl/api/v1/propostas/$id"
    if ($p.Status -eq 200) { $proposta = $p.Corpo }
    if ($proposta) {
        $c = Invoke-Get "$CartoesUrl/api/v1/cartoes/$id"
        if ($c.Status -eq 200 -and @($c.Corpo).Count -ge $esperado.Quantidade) { $cartoes = @($c.Corpo); break }
    }
    if ($relogio.Elapsed.TotalSeconds -ge $LimiteSegundos) { break }
    Start-Sleep -Seconds $IntervaloSegundos
}

if (-not $proposta -or -not $cartoes) {
    $o = if ($proposta) { 'proposta OK, cartoes ausentes' } else { 'proposta ausente' }
    Write-Host "REPROVADO: tempo esgotado em $LimiteSegundos s ($o)." -ForegroundColor Red
    Write-Host 'Inspecione as filas e as DLQs (*_error) em http://localhost:15672 (aba Queues).'
    exit 1
}

$erros = @()
if ($proposta.score -ne $esperado.Score) { $erros += "score $($proposta.score) != $($esperado.Score)" }
if ($proposta.status -ne $esperado.Status) { $erros += "status $($proposta.status) != $($esperado.Status)" }
if ([decimal]$proposta.limitePorCartao -ne $esperado.Limite) { $erros += "limitePorCartao $($proposta.limitePorCartao) != $($esperado.Limite)" }
if ($proposta.quantidadeCartoes -ne $esperado.Quantidade) { $erros += "quantidadeCartoes $($proposta.quantidadeCartoes) != $($esperado.Quantidade)" }
if ($cartoes.Count -ne $esperado.Quantidade) { $erros += "cartoes $($cartoes.Count) != $($esperado.Quantidade)" }
foreach ($x in $cartoes) { if ([decimal]$x.limite -ne $esperado.Limite) { $erros += "cartao $($x.sequencia) com limite $($x.limite)" } }

if ($erros.Count -gt 0) {
    Write-Host ('REPROVADO: ' + ($erros -join '; ')) -ForegroundColor Red
    exit 1
}
Write-Host ("APROVADO em {0:N1} s: score {1}, {2}, {3} cartao(oes) de {4}." -f `
    $relogio.Elapsed.TotalSeconds, $proposta.score, $proposta.status, $cartoes.Count, $esperado.Limite) -ForegroundColor Green
Write-Host "clienteId: $id"
exit 0