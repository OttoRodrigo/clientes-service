# clientes-service

## Responsabilidade

O `clientes-service` é a porta de entrada do sistema de concessão de crédito. Ele expõe uma API REST para cadastrar e consultar clientes e grava os dados no PostgreSQL (`clientes_db`). A cada cadastro bem-sucedido, publica o evento `ClienteCadastrado` no RabbitMQ por meio de um outbox transacional, para que o `propostas-service` inicie a análise de crédito. Este serviço não consome nenhum evento.

Este README também concentra as instruções de infraestrutura local (PostgreSQL e RabbitMQ) e o fluxograma, que valem para os três serviços (`clientes-service`, `propostas-service` e `cartoes-service`).

## Fluxograma da solução

![Fluxograma da solução](docs/fluxograma.png)

Arquivo editável: [`docs/fluxograma.drawio`](docs/fluxograma.drawio) (abre em https://app.diagrams.net). Imagem exportada: [`docs/fluxograma.png`](docs/fluxograma.png).

Resumo do fluxo: `POST /api/v1/clientes` grava o cliente e o outbox na mesma transação, o RabbitMQ entrega `ClienteCadastrado` ao `propostas-service`, que calcula o score, grava a proposta e publica `PropostaGerada`. O `cartoes-service` consome esse evento e emite 0, 1 ou 2 cartões. Falhas nos consumidores passam por retry e terminam na fila `_error` (DLQ).

## Pré-requisitos

| Ferramenta | Versão | Verificação |
|---|---|---|
| SDK .NET | 10.0 | `dotnet --version` |
| PostgreSQL | 18 (obrigatória; porta 5433 neste ambiente) | `psql --version` (deve iniciar em `psql (PostgreSQL) 18`) |
| RabbitMQ Server com Erlang/OTP | RabbitMQ 3.13 ou superior, com o plugin `rabbitmq_management` | `Get-Service RabbitMQ` |
| Git | 2.40 | `git --version` |
| `dotnet-ef` (opcional, para migrations) | 10.x | `dotnet ef --version` |
| PowerShell 7 (`pwsh`) | 7.x (o Windows PowerShell 5.1, `powershell`, também executa os scripts) | `pwsh --version` |

Para conferir tudo de uma vez, execute na raiz do repositório:

```powershell
pwsh scripts/validar-ambiente.ps1   # ou: powershell -File scripts/validar-ambiente.ps1
```

O script imprime `OK` para cada ferramenta presente ou o comando de correção para a que faltar.

## Instalação local de PostgreSQL e RabbitMQ (Windows)

Os dois são instalados nativamente e rodam como serviços do Windows.

```powershell
winget install PostgreSQL.PostgreSQL.18
winget install Erlang.ErlangOTP
winget install Pivotal.RabbitMQ
```

Neste ambiente, o PostgreSQL 18 escuta na porta **5433**, pois a porta padrão 5432 já é usada por um PostgreSQL 17. Se a sua instalação usar 5432, ajuste a porta nos comandos e na connection string.

### Habilitar o painel do RabbitMQ (`rabbitmq_management`)

Em um PowerShell como administrador:

```powershell
rabbitmq-plugins enable rabbitmq_management
Restart-Service RabbitMQ
```

O painel fica em http://localhost:15672 e o AMQP na porta 5672.

### Criar o usuário da aplicação no RabbitMQ

O usuário `guest` só aceita conexões de localhost, então crie um usuário próprio (como administrador). Os valores entre `<>` são placeholders; escolha os seus.

```powershell
pwsh infra/rabbitmq-usuario.ps1 -Usuario '<USUARIO_RABBITMQ>' -Senha '<SENHA_RABBITMQ>'
```

O script executa `rabbitmqctl add_user`, `set_permissions -p / ".*" ".*" ".*"` e `set_user_tags administrator`.

### Criar os bancos (`infra/init-db.sql`)

O script [`infra/init-db.sql`](infra/init-db.sql) cria, de forma idempotente, os três bancos lógicos: `clientes_db`, `propostas_db` e `cartoes_db`. Ele usa `\gexec`, que só funciona no `psql`.

```powershell
$env:PGPASSWORD = '<SENHA_POSTGRES>'   # vale apenas nesta sessão do PowerShell
psql -U postgres -p 5433 -f infra/init-db.sql
```

Se o `psql` não estiver no PATH, use `C:\Program Files\PostgreSQL\18\bin\psql.exe`.

### Verificar os serviços do Windows

```powershell
Get-Service postgresql*
Get-Service RabbitMQ
```

O PostgreSQL 18 aparece como `postgresql-x64-18` e todos devem estar com o status `Running`. Para checar também portas, painel e `SELECT 1`, use:

```powershell
pwsh scripts/checar-infra.ps1   # ou: powershell -File scripts/checar-infra.ps1
```

Saída esperada: `OK` em `TCP 5433`, `TCP 5672`, `HTTP 15672`, `SELECT 1`, `Servico postgresql-x64-18` e `Servico RabbitMQ`, terminando em `Infraestrutura OK.` (código de saída 0). O script lê a senha do `postgres` de `PGPASSWORD`.

## Variáveis de ambiente

Nenhuma credencial real é versionada. Defina os valores como variáveis de ambiente, com `dotnet user-secrets` ou em `src/Clientes.Api/appsettings.Development.json` (ignorado pelo Git; use [`appsettings.Development.json.example`](src/Clientes.Api/appsettings.Development.json.example) como modelo).

| Variável | Finalidade | Obrigatória | Exemplo (placeholder) |
|---|---|---|---|
| `ConnectionStrings__Postgres` | Conexão com o `clientes_db` | Sim | `Host=localhost;Port=5433;Database=clientes_db;Username=<USUARIO>;Password=<SENHA>` |
| `RabbitMq__Host` | Host do RabbitMQ | Não (padrão `localhost`) | `localhost` |
| `RabbitMq__Username` | Usuário do RabbitMQ | Sim | `<USUARIO_RABBITMQ>` |
| `RabbitMq__Password` | Senha do usuário do RabbitMQ | Sim | `<SENHA_RABBITMQ>` |
| `ASPNETCORE_URLS` | URL de escuta da API | Não (use `http://localhost:5001`) | `http://localhost:5001` |
| `ASPNETCORE_ENVIRONMENT` | Ambiente; em `Development` as migrations são aplicadas na subida | Não | `Development` |

Os mesmos nomes valem nos outros serviços, trocando o banco (`propostas_db`, `cartoes_db`) e a porta (5002 para o `propostas-service` e 5003 para o `cartoes-service`, ambos iniciados com `--no-launch-profile`). Há mais detalhes em [`infra/variaveis-ambiente.md`](infra/variaveis-ambiente.md).

## Execução local

1. Instale PostgreSQL e RabbitMQ e habilite o `rabbitmq_management` (seção acima).
2. Confirme que os serviços estão ativos: `Get-Service postgresql*` e `Get-Service RabbitMQ`.
3. Crie os bancos: `psql -U postgres -p 5433 -f infra/init-db.sql`.
4. Crie o usuário do RabbitMQ: `pwsh infra/rabbitmq-usuario.ps1 -Usuario '<USUARIO_RABBITMQ>' -Senha '<SENHA_RABBITMQ>'` (ou `powershell -File infra/rabbitmq-usuario.ps1 ...`).
5. Defina as variáveis de ambiente na sessão atual (troque os placeholders):

   ```powershell
   $env:ConnectionStrings__Postgres = 'Host=localhost;Port=5433;Database=clientes_db;Username=<USUARIO>;Password=<SENHA>'
   $env:RabbitMq__Host = 'localhost'
   $env:RabbitMq__Username = '<USUARIO_RABBITMQ>'
   $env:RabbitMq__Password = '<SENHA_RABBITMQ>'
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   $env:ASPNETCORE_URLS = 'http://localhost:5001'
   ```

6. Compile: `dotnet build`.
7. Suba a API (o `--no-launch-profile` evita que o `launchSettings.json`, que usa a porta 5039, sobrescreva a URL):

   ```powershell
   dotnet run --project src/Clientes.Api --no-launch-profile
   ```

   Na primeira subida em `Development`, as migrations criam as tabelas `Clientes` e as do outbox (`OutboxMessage`, `OutboxState`, `InboxState`).
8. Verifique que o serviço responde. Um cliente inexistente retorna 404 e prova que API e banco estão ativos:

   ```powershell
   curl.exe -i http://localhost:5001/api/v1/clientes/00000000-0000-0000-0000-000000000000
   ```

   O Swagger fica em http://localhost:5001/swagger.

## Endpoints

| Método | Caminho | Respostas |
|---|---|---|
| POST | `/api/v1/clientes` | 201, 400, 409, 503 |
| GET | `/api/v1/clientes/{id}` | 200, 404, 503 |

O CPF aceita 11 dígitos válidos (dígitos verificadores conferidos, sem todos os dígitos iguais). O e-mail deve ter formato válido e até 254 caracteres. Um 503 indica PostgreSQL indisponível, e nada é gravado.

### POST /api/v1/clientes

Requisição:

```http
POST /api/v1/clientes
Content-Type: application/json

{ "nome": "Maria Silva", "cpf": "52998224725", "email": "maria@exemplo.com" }
```

Sucesso (`201 Created`, cabeçalho `Location: /api/v1/clientes/{id}`):

```json
{ "id": "3f1c6b0e-8a2d-4c57-9d1e-5b7f2a9c4e10" }
```

Erro de validação (`400 Bad Request`, todos os campos inválidos são listados):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "cpf": ["CPF invalido."],
    "email": ["E-mail invalido."]
  }
}
```

Campos ausentes ou em branco geram `"Campo obrigatorio ausente ou em branco."` no campo correspondente. CPF já cadastrado retorna `409 Conflict` com `ProblemDetails` e a mensagem `CPF ja cadastrado.`.

### GET /api/v1/clientes/{id}

Requisição:

```http
GET /api/v1/clientes/3f1c6b0e-8a2d-4c57-9d1e-5b7f2a9c4e10
```

Sucesso (`200 OK`):

```json
{ "id": "3f1c6b0e-8a2d-4c57-9d1e-5b7f2a9c4e10", "nome": "Maria Silva", "cpf": "52998224725", "email": "maria@exemplo.com" }
```

Erro (`404 Not Found`, cliente inexistente):

```json
{ "title": "Nao encontrado", "status": 404, "detail": "Cliente nao encontrado." }
```

Um `id` que não seja GUID não casa com a rota e também retorna 404.

Exemplo completo com `curl`:

```powershell
curl.exe -i -X POST http://localhost:5001/api/v1/clientes -H "Content-Type: application/json" -d '{\"nome\":\"Maria Silva\",\"cpf\":\"52998224725\",\"email\":\"maria@exemplo.com\"}'
```

## Eventos

### Publicados

| Evento | Direção | Exchange | Quando |
|---|---|---|---|
| `ClienteCadastrado` | Publicado | `Credito.Contratos:ClienteCadastrado` (nome gerado pelo MassTransit, tipo fanout) | Após cada cadastro com sucesso, exatamente um por cliente |

A fila que recebe o evento é `propostas-cliente-cadastrado`, declarada pelo `propostas-service`. Este serviço não declara filas.

Payload:

```json
{ "clienteId": "3f1c6b0e-8a2d-4c57-9d1e-5b7f2a9c4e10", "nome": "Maria Silva", "cpf": "52998224725", "email": "maria@exemplo.com" }
```

### Consumidos

Nenhum.

O contrato (`record ClienteCadastrado(Guid ClienteId, string Nome, string Cpf, string Email)`, namespace `Credito.Contratos`) é duplicado em cada serviço, em `src/Clientes.Infrastructure/Mensageria/Contratos/`. Ao alterá-lo, atualize também as cópias de `propostas-service` e `cartoes-service`.

## Decisões técnicas

- **MassTransit com RabbitMQ.** Fornecem retry, DLQ e outbox com EF Core prontos, sem código de infraestrutura próprio. O MassTransit nomeia a exchange como `Namespace:Tipo`, então cada serviço declara o mesmo record em vez de compartilhar um pacote NuGet.
- **PostgreSQL com EF Core.** Um banco lógico por serviço (`clientes_db`, `propostas_db`, `cartoes_db`) em uma única instância. O CPF é armazenado só com dígitos e tem índice único. As migrations ficam em `Clientes.Infrastructure` e são aplicadas na subida em `Development`.
- **Outbox transacional.** Cliente e evento são gravados na mesma transação (`UseBusOutbox`). Se o RabbitMQ estiver fora do ar, o cadastro retorna 201 e o evento é entregue quando o broker voltar (consulta do outbox a cada 1 s).
- **Retry.** Este serviço só publica; o retry de 3 tentativas (1 s, 2 s e 4 s) é configurado nos consumidores de `propostas-service` e `cartoes-service`.
- **DLQ.** Mensagens que esgotam o retry vão para `<fila>_error`: `propostas-cliente-cadastrado_error` e `cartoes-proposta-gerada_error`. Não são reentregues automaticamente.
- **Idempotência.** O CPF duplicado é barrado por checagem prévia e pelo índice único (409). O outbox garante um evento por cliente. Propostas e cartões tratam a reentrega com `ClienteId` único e (`ClienteId`, `Sequencia`) único.
- **Premissas de score.** O cálculo ocorre no `propostas-service`: `min(RendaMensal ÷ 20, 500) + min(TempoRelacionamentoMeses × 3, 300) + (200 − QuantidadeAtrasos × 50)`, com faixas 0 a 100 Negado, 101 a 500 Aprovado com 1 cartão de R$ 1.000,00 e 501 a 1000 Aprovado com 2 cartões de R$ 5.000,00. Os `DadosScore` são simulados a partir dos dígitos do CPF (`RendaMensal = 1000 + soma dos dígitos × 100`, `TempoRelacionamentoMeses = d10 × 12 + d11`, `QuantidadeAtrasos = d1 mod 5`). Em produção, esses dados viriam de um serviço externo (bureau de crédito).
- **Sem autenticação, sem API Gateway e sem MediatR.** Escolha de escopo do MVP. Cada endpoint chama diretamente um handler registrado por DI.

## Testes

Na raiz do repositório:

```powershell
dotnet test
```

Resultado esperado: código de saída 0, 0 testes com falha e 0 ignorados (hoje, `Aprovado! – Com falha: 0, Aprovado: 41, Ignorado: 0, Total: 41`). Os testes cobrem validação de CPF e e-mail, os handlers de cadastro e consulta e o middleware de erros. Não precisam de banco nem de RabbitMQ. Um teste que falhe encerra o comando com código diferente de 0 e mostra o nome do teste e a diferença entre esperado e obtido.

## Inspecionar filas e DLQ no RabbitMQ

1. Abra http://localhost:15672 e entre com o usuário criado em `infra/rabbitmq-usuario.ps1` (exemplo: `<USUARIO_RABBITMQ>`; senha: `<SENHA_RABBITMQ>`).
2. Abra a aba **Queues and Streams**. As filas `propostas-cliente-cadastrado` e `cartoes-proposta-gerada` aparecem depois que os respectivos serviços sobem pela primeira vez.
3. As mensagens mortas ficam nas filas `propostas-cliente-cadastrado_error` e `cartoes-proposta-gerada_error`. A coluna **Ready** mostra quantas há.
4. Clique na fila `_error`, abra **Get messages**, escolha `Ack mode: Nack message requeue true` e clique em **Get Message(s)**. O corpo mostra o evento original e os headers `MT-Fault-*` trazem a exceção.
5. Para reprocessar manualmente, use **Move messages** (plugin shovel) ou republique o payload na exchange do evento. Não há reentrega automática.
6. Para ver o evento publicado por este serviço, abra a aba **Exchanges** e localize `Credito.Contratos:ClienteCadastrado`.

## Roteiro do outbox com broker parado

`scripts/testar-outbox-broker-parado.ps1` para o RabbitMQ, cadastra um cliente, confere 1 registro em `OutboxMessage`, religa o broker e mede o tempo até a tabela esvaziar (limite de 60 s). Com `clientes-service` e `propostas-service` em execução e `PGPASSWORD` definida, rode `pwsh scripts/testar-outbox-broker-parado.ps1` (ou `powershell -File scripts/testar-outbox-broker-parado.ps1`). Sem privilégio de administrador, o roteiro pausa e pede `Stop-Service RabbitMQ` e depois `Start-Service RabbitMQ` em um PowerShell de administrador. Resultado esperado: POST 201 com o broker parado, 1 registro pendente, tabela vazia em até 60 s após religar e `GET /api/v1/propostas/{clienteId}` com 200.
## Estrutura

```text
clientes-service/
├── docs/fluxograma.drawio, docs/fluxograma.png
├── infra/init-db.sql, rabbitmq-usuario.ps1, variaveis-ambiente.md
├── scripts/validar-ambiente.ps1, checar-infra.ps1
├── src/
│   ├── Clientes.Api/            (Program.cs, Endpoints/, Middleware/)
│   ├── Clientes.Application/    (handlers, abstrações, DTOs)
│   ├── Clientes.Domain/         (Cliente, CpfValidador, EmailValidador)
│   └── Clientes.Infrastructure/ (Persistence/, Migrations/, Mensageria/)
└── tests/Clientes.Tests/
```

O fluxo de Git é Git Flow (`main`, `develop`, `feature/...`) com commits no formato `<tipo>: <descrição>`.

## Próximos passos

Itens ainda não implementados, que podem ser a evolução do serviço:

- Health checks (`/health`) para banco e broker.
- Correlation id nas requisições e logging estruturado.
- `Dockerfile`, `docker-compose` e pipeline de CI.
- Testes de integração com Testcontainers.
- Fixar as versões dos pacotes NuGet.
- O evento `ClienteCadastrado` carrega nome, CPF e e-mail pelo broker. São dados pessoais; em produção, avaliar minimização ou criptografia desses campos.
- O Swagger fica ativo em todos os ambientes, e as migrations automáticas rodam só em `Development`.
