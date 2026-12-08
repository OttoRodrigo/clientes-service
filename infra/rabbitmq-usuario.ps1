# Cria o usuario proprio do RabbitMQ (o usuario guest so aceita conexoes de localhost).
# Execute em PowerShell como administrador (ou com o cookie Erlang acessivel).
# Uso: pwsh infra/rabbitmq-usuario.ps1 -Usuario <USUARIO> -Senha <SENHA> (ou powershell -File ...)
param(
    [Parameter(Mandatory = $true)][string]$Usuario,
    [Parameter(Mandatory = $true)][string]$Senha,
    [string]$VHost = '/'
)

$sbin = Get-ChildItem 'C:\Program Files\RabbitMQ Server\rabbitmq_server-*\sbin\rabbitmqctl.bat' |
    Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $sbin) { $sbin = 'rabbitmqctl' }

& $sbin add_user $Usuario $Senha
& $sbin set_permissions -p $VHost $Usuario '.*' '.*' '.*'
& $sbin set_user_tags $Usuario administrator
& $sbin list_users
