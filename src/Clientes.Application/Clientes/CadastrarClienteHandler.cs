using Clientes.Application.Abstracoes;
using Clientes.Application.Comum;
using Clientes.Domain;
using Clientes.Domain.Validacoes;

namespace Clientes.Application.Clientes;

public sealed class CadastrarClienteHandler(
    IClienteRepository repositorio,
    IPublicadorEventos publicador,
    IUnitOfWork unitOfWork) : ICadastrarClienteHandler
{
    public async Task<Resultado<Guid>> HandleAsync(CadastrarClienteComando comando, CancellationToken ct)
    {
        var erros = Validar(comando);
        if (erros.Count > 0)
        {
            return Resultado<Guid>.Falha(erros);
        }

        var cpf = comando.Cpf!;
        if (await repositorio.ExistePorCpfAsync(cpf, ct))
        {
            return Resultado<Guid>.Falha(new Erro(TipoErro.Conflito, "cpf", "CPF ja cadastrado."));
        }

        var cliente = new Cliente(comando.Nome!.Trim(), cpf, comando.Email!.Trim());
        await repositorio.AdicionarAsync(cliente, ct);
        await publicador.PublicarClienteCadastradoAsync(cliente, ct);
        await unitOfWork.SalvarAlteracoesAsync(ct);

        return Resultado<Guid>.Ok(cliente.Id);
    }

    private static List<Erro> Validar(CadastrarClienteComando comando)
    {
        var erros = new List<Erro>();

        if (string.IsNullOrWhiteSpace(comando.Nome))
        {
            erros.Add(Obrigatorio("nome"));
        }

        if (string.IsNullOrWhiteSpace(comando.Cpf))
        {
            erros.Add(Obrigatorio("cpf"));
        }
        else if (!CpfValidador.EhValido(comando.Cpf))
        {
            erros.Add(new Erro(TipoErro.Validacao, "cpf", "CPF invalido."));
        }

        if (string.IsNullOrWhiteSpace(comando.Email))
        {
            erros.Add(Obrigatorio("email"));
        }
        else if (!EmailValidador.EhValido(comando.Email.Trim()))
        {
            erros.Add(new Erro(TipoErro.Validacao, "email", "E-mail invalido."));
        }

        return erros;
    }

    private static Erro Obrigatorio(string campo) =>
        new(TipoErro.Validacao, campo, "Campo obrigatorio ausente ou em branco.");
}
