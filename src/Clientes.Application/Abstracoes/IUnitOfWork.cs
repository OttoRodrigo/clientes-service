namespace Clientes.Application.Abstracoes;

public interface IUnitOfWork
{
    Task<int> SalvarAlteracoesAsync(CancellationToken ct);
}
