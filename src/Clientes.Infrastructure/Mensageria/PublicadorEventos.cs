using Clientes.Application.Abstracoes;
using Clientes.Domain;
using Credito.Contratos;
using MassTransit;
namespace Clientes.Infrastructure.Mensageria;
public sealed class PublicadorEventos(IPublishEndpoint publishEndpoint) : IPublicadorEventos
{
    public Task PublicarClienteCadastradoAsync(Cliente cliente, CancellationToken ct) =>
        publishEndpoint.Publish(new ClienteCadastrado(cliente.Id, cliente.Nome, cliente.Cpf, cliente.Email), ct);
}
