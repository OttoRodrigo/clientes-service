namespace Clientes.Domain.Validacoes;

public static class CpfValidador
{
    private const int Tamanho = 11;

    public static bool EhValido(string? cpf)
    {
        if (cpf is null || cpf.Length != Tamanho)
        {
            return false;
        }

        foreach (var c in cpf)
        {
            if (c < '0' || c > '9')
            {
                return false;
            }
        }

        if (cpf.All(c => c == cpf[0]))
        {
            return false;
        }

        return CalcularDigito(cpf, 9) == cpf[9] - '0'
            && CalcularDigito(cpf, 10) == cpf[10] - '0';
    }

    private static int CalcularDigito(string cpf, int quantidade)
    {
        var soma = 0;
        for (var i = 0; i < quantidade; i++)
        {
            soma += (cpf[i] - '0') * (quantidade + 1 - i);
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
