# Valida as ferramentas do ambiente. Imprime OK ou o comando winget/dotnet de correcao.
$ErrorActionPreference = 'Continue'

$verificacoes = @(
    @{ Nome = '.NET SDK';  Comando = { dotnet --version };    Esperado = '10.';
       Correcao = 'winget install Microsoft.DotNet.SDK.10' },
    @{ Nome = 'PostgreSQL'; Comando = { psql --version };      Esperado = 'psql (PostgreSQL) 16';
       Correcao = 'winget install PostgreSQL.PostgreSQL.16' },
    @{ Nome = 'Git';        Comando = { git --version };       Esperado = 'git version';
       Correcao = 'winget install Git.Git' },
    @{ Nome = 'dotnet-ef';  Comando = { dotnet ef --version }; Esperado = 'Entity Framework Core .NET Command-line Tools 10.';
       Correcao = 'dotnet tool install --global dotnet-ef --version 10.*' },
    @{ Nome = 'Erlang/OTP'; Comando = { Get-Command erl -ErrorAction Stop | Out-Null; 'erl' }; Esperado = 'erl';
       Correcao = 'winget install Erlang.ErlangOTP' },
    @{ Nome = 'RabbitMQ Server'; Comando = { Get-Service RabbitMQ -ErrorAction Stop | Out-Null; 'RabbitMQ' }; Esperado = 'RabbitMQ';
       Correcao = 'winget install Pivotal.RabbitMQ' },
    @{ Nome = 'rabbitmq_management'; Comando = {
           $p = Get-ChildItem "$env:ProgramFiles\RabbitMQ Server\*\sbin\rabbitmq-plugins.bat" -ErrorAction Stop | Select-Object -First 1
           (& $p.FullName list -e -m 2>&1) -join "`n" };
       Esperado = 'rabbitmq_management';
       Correcao = 'rabbitmq-plugins enable rabbitmq_management' },
    @{ Nome = 'Cliente HTTP (curl)'; Comando = { curl.exe --version }; Esperado = 'curl';
       Correcao = 'winget install cURL.cURL' }
)

$falhas = 0
foreach ($v in $verificacoes) {
    $saida = ''
    try { $saida = ((& $v.Comando 2>&1) | Out-String).Trim() } catch { $saida = '' }
    if ($saida.StartsWith($v.Esperado) -or ($v.Nome -eq 'rabbitmq_management' -and $saida -like '*rabbitmq_management*') -or ($v.Nome -eq 'dotnet-ef' -and $saida -like "*$($v.Esperado)*")) {
        Write-Host "OK  $($v.Nome)"
    } else {
        $falhas++
        Write-Host "FALHA $($v.Nome). Corrija com: $($v.Correcao)"
    }
}

if ($falhas -gt 0) { exit 1 }
exit 0
