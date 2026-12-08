using Clientes.Domain;

namespace Clientes.Application.Abstracoes;

public interface IClienteRepository
{
    Task AdicionarAsync(Cliente cliente, CancellationToken ct);
    Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistePorCpfAsync(string cpf, CancellationToken ct);
}
