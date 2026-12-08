using Clientes.Application.Abstracoes;
using Clientes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Clientes.Infrastructure.Persistence;

public sealed class ClienteRepository(ClientesDbContext db) : IClienteRepository
{
    public async Task AdicionarAsync(Cliente cliente, CancellationToken ct) =>
        await db.Clientes.AddAsync(cliente, ct);

    public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken ct) =>
        db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistePorCpfAsync(string cpf, CancellationToken ct) =>
        db.Clientes.AnyAsync(c => c.Cpf == cpf, ct);
}
