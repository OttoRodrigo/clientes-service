using System.Text.RegularExpressions;

namespace Clientes.Domain.Validacoes;

public static partial class EmailValidador
{
    private const int TamanhoMaximo = 254;

    [GeneratedRegex(@"^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?)*\.[A-Za-z]{2,}$")]
    private static partial Regex Formato();

    public static bool EhValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > TamanhoMaximo)
        {
            return false;
        }

        return Formato().IsMatch(email);
    }
}
