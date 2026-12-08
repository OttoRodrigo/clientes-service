# Variáveis de ambiente e portas

Use apenas placeholders em arquivos versionados. Valores reais ficam em variáveis de ambiente ou em `appsettings.Development.json` (ignorado pelo Git).

## Variáveis

| Variável | Descrição | Exemplo (placeholder) |
|---|---|---|
| `ConnectionStrings__Postgres` | Conexão com o banco do serviço | `Host=localhost;Port=5433;Database=<BANCO>;Username=<USUARIO>;Password=<SENHA>` |
| `RabbitMq__Host` | Host do RabbitMQ | `localhost` |
| `RabbitMq__Username` | Usuário do RabbitMQ (criado por `infra/rabbitmq-usuario.ps1`) | `<USUARIO_RABBITMQ>` |
| `RabbitMq__Password` | Senha do usuário do RabbitMQ | `<SENHA_RABBITMQ>` |
| `ASPNETCORE_URLS` | URL de escuta da API | `http://localhost:<PORTA_HTTP>` |

`<BANCO>` é `clientes_db`, `propostas_db` ou `cartoes_db`, conforme o serviço.

## Portas

| Porta | Uso |
|---|---|
| 5433 | PostgreSQL 18 deste ambiente. A 5432 padrão está ocupada pelo PostgreSQL 17. |
| 5672 | RabbitMQ (AMQP) |
| 15672 | RabbitMQ painel de gerenciamento (HTTP) |

## Preparação

```powershell
$env:PGPASSWORD = '<SENHA_POSTGRES>'   # apenas na sessão
psql -U postgres -p 5433 -f infra/init-db.sql
pwsh infra/rabbitmq-usuario.ps1 -Usuario '<USUARIO_RABBITMQ>' -Senha '<SENHA_RABBITMQ>'   # como administrador; ou use powershell -File
pwsh scripts/checar-infra.ps1   # ou: powershell -File scripts/checar-infra.ps1
```
