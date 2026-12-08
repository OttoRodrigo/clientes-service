using Clientes.Application.Comum;

namespace Clientes.Application.Clientes;

public interface ICadastrarClienteHandler
{
    Task<Resultado<Guid>> HandleAsync(CadastrarClienteComando comando, CancellationToken ct);
}

public interface IObterClientePorIdHandler
{
    Task<ClienteDto?> HandleAsync(Guid id, CancellationToken ct);
}
