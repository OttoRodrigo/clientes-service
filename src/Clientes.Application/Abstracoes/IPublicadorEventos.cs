using Clientes.Domain;

namespace Clientes.Application.Abstracoes;

public interface IPublicadorEventos
{
    Task PublicarClienteCadastradoAsync(Cliente cliente, CancellationToken ct);
}
