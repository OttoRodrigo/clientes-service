using Clientes.Application.Abstracoes;
using Clientes.Domain;

namespace Clientes.Tests.Fakes;

public sealed class ClienteRepositoryFake : IClienteRepository
{
    public List<Cliente> Clientes { get; } = [];

    public Task AdicionarAsync(Cliente cliente, CancellationToken ct)
    {
        Clientes.Add(cliente);
        return Task.CompletedTask;
    }

    public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Clientes.FirstOrDefault(c => c.Id == id));

    public Task<bool> ExistePorCpfAsync(string cpf, CancellationToken ct) =>
        Task.FromResult(Clientes.Any(c => c.Cpf == cpf));
}

public sealed class PublicadorEventosFake : IPublicadorEventos
{
    public List<Cliente> Publicados { get; } = [];

    public Task PublicarClienteCadastradoAsync(Cliente cliente, CancellationToken ct)
    {
        Publicados.Add(cliente);
        return Task.CompletedTask;
    }
}

public sealed class UnitOfWorkFake : IUnitOfWork
{
    public int Commits { get; private set; }

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct)
    {
        Commits++;
        return Task.FromResult(1);
    }
}
