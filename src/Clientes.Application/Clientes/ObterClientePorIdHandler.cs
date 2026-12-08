using Clientes.Application.Abstracoes;

namespace Clientes.Application.Clientes;

public sealed class ObterClientePorIdHandler(IClienteRepository repositorio) : IObterClientePorIdHandler
{
    public async Task<ClienteDto?> HandleAsync(Guid id, CancellationToken ct)
    {
        var cliente = await repositorio.ObterPorIdAsync(id, ct);

        return cliente is null
            ? null
            : new ClienteDto(cliente.Id, cliente.Nome, cliente.Cpf, cliente.Email);
    }
}
