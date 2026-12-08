namespace Clientes.Application.Comum;

public sealed class Resultado<T>
{
    private readonly T? _valor;

    private Resultado(T? valor, IReadOnlyList<Erro> erros)
    {
        _valor = valor;
        Erros = erros;
    }

    public bool Sucesso => Erros.Count == 0;

    public IReadOnlyList<Erro> Erros { get; }

    public T Valor => Sucesso
        ? _valor!
        : throw new InvalidOperationException("O resultado possui erros e nao tem valor.");

    public static Resultado<T> Ok(T valor) => new(valor, []);

    public static Resultado<T> Falha(IEnumerable<Erro> erros)
    {
        var lista = erros.ToList();
        if (lista.Count == 0)
        {
            throw new ArgumentException("Informe ao menos um erro.", nameof(erros));
        }

        return new Resultado<T>(default, lista);
    }

    public static Resultado<T> Falha(Erro erro) => Falha([erro]);
}
