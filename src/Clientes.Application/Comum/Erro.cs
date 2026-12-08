namespace Clientes.Application.Comum;

public enum TipoErro
{
    Validacao,
    Conflito
}

public sealed record Erro(TipoErro Tipo, string Campo, string Mensagem);
