using Clientes.Application.Abstracoes;

namespace Clientes.Infrastructure.Persistence;

public sealed class UnitOfWork(ClientesDbContext db) : IUnitOfWork
{
    public Task<int> SalvarAlteracoesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
