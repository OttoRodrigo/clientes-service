using Clientes.Application.Abstracoes;
using Clientes.Domain;
namespace Clientes.Api.Mensageria;
// Provisorio: sera substituido pelo publicador com outbox do MassTransit (tarefa 2.9).
public sealed class PublicadorEventosNulo : IPublicadorEventos
{
    public Task PublicarClienteCadastradoAsync(Cliente cliente, CancellationToken ct) => Task.CompletedTask;
}
