# Valida as ferramentas do ambiente. Imprime OK ou o comando/link de correcao.
$ErrorActionPreference = 'Continue'

# Recarrega o PATH a partir do registro e inclui pastas de instalacao conhecidas.
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')
$extras = @('C:\Program Files\PowerShell\7', 'C:\Program Files\Erlang OTP\bin')
$extras += Get-ChildItem 'C:\Program Files\PostgreSQL\*\bin' -ErrorAction SilentlyContinue |
    Sort-Object { [int]($_.Parent.Name) } -Descending | ForEach-Object FullName
foreach ($d in $extras) { if ((Test-Path $d) -and ($env:Path -notlike "*$d*")) { $env:Path += ";$d" } }
if (-not $env:ERLANG_HOME) { $env:ERLANG_HOME = [Environment]::GetEnvironmentVariable('ERLANG_HOME', 'Machine') }

$verificacoes = @(
    @{ Nome = '.NET SDK'; Comando = { dotnet --version }; Teste = { param($s) $s -match '^10\.' };
       Correcao = 'winget install Microsoft.DotNet.SDK.10' },
    @{ Nome = 'PostgreSQL (16 ou superior)'; Comando = { psql --version }; Teste = { param($s) $s -match 'psql \(PostgreSQL\) (\d+)' -and [int]$Matches[1] -ge 16 };
       Correcao = 'winget install PostgreSQL.PostgreSQL.16 ou https://www.postgresql.org/download/windows/' },
    @{ Nome = 'Git'; Comando = { git --version }; Teste = { param($s) $s -match '^git version' };
       Correcao = 'winget install Git.Git' },
    @{ Nome = 'dotnet-ef'; Comando = { dotnet ef --version }; Teste = { param($s) $s -match 'Entity Framework Core' -and $s -match '10\.' };
       Correcao = 'dotnet tool install --global dotnet-ef --version 10.*' },
    @{ Nome = 'PowerShell 7 (pwsh)'; Comando = { pwsh --version }; Teste = { param($s) $s -match '^PowerShell 7' };
       Correcao = 'winget install Microsoft.PowerShell ou https://aka.ms/powershell' },
    @{ Nome = 'Erlang/OTP'; Comando = { Get-Command erl -ErrorAction Stop | Out-Null; 'erl' }; Teste = { param($s) $s -eq 'erl' };
       Correcao = 'winget install Erlang.ErlangOTP' },
    @{ Nome = 'RabbitMQ Server'; Comando = { Get-Service RabbitMQ -ErrorAction Stop | Out-Null; 'RabbitMQ' }; Teste = { param($s) $s -eq 'RabbitMQ' };
       Correcao = 'winget install Pivotal.RabbitMQ' },
    @{ Nome = 'rabbitmq_management'; Comando = {
           $p = Get-ChildItem "$env:ProgramFiles\RabbitMQ Server\*\sbin\rabbitmq-plugins.bat" -ErrorAction Stop | Select-Object -First 1
           (& $p.FullName list -e -m 2>&1) -join "`n" };
       Teste = { param($s) $s -match 'rabbitmq_management' };
       Correcao = 'rabbitmq-plugins enable rabbitmq_management (como administrador) e reiniciar o servico RabbitMQ' },
    @{ Nome = 'Cliente HTTP (curl)'; Comando = { curl.exe --version }; Teste = { param($s) $s -match '^curl' };
       Correcao = 'winget install cURL.cURL' }
)

$falhas = 0
foreach ($v in $verificacoes) {
    $saida = ''
    try { $saida = ((& $v.Comando 2>&1) | Out-String).Trim() } catch { $saida = '' }
    if (& $v.Teste $saida) {
        Write-Host "OK  $($v.Nome)"
    } else {
        $falhas++
        Write-Host "FALHA $($v.Nome). Corrija com: $($v.Correcao)"
    }
}

if ($falhas -gt 0) { exit 1 }
exit 0
