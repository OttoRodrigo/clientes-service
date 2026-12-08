using Clientes.Application.Clientes;
using Clientes.Application.Comum;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
namespace Clientes.Api.Endpoints;
public static class ClientesEndpoints
{
    public sealed record ClienteCriadoResposta(Guid Id);
    public static IEndpointRouteBuilder MapClientes(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/clientes").WithTags("Clientes");
        grupo.MapPost("/", CadastrarAsync)
            .WithName("CadastrarCliente")
            .WithSummary("Cadastra um cliente")
            .Produces<ClienteCriadoResposta>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        grupo.MapGet("/{id:guid}", ObterAsync)
            .WithName("ObterClientePorId")
            .WithSummary("Consulta um cliente pelo id")
            .Produces<ClienteDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return app;
    }
    private static async Task<IResult> CadastrarAsync(
        CadastrarClienteComando comando, ICadastrarClienteHandler handler, CancellationToken ct)
    {
        var resultado = await handler.HandleAsync(comando, ct);
        if (resultado.Sucesso)
        {
            var id = resultado.Valor;
            return Results.Created($"/api/v1/clientes/{id}", new ClienteCriadoResposta(id));
        }
        if (resultado.Erros.Any(e => e.Tipo == TipoErro.Conflito))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflito",
                detail: resultado.Erros.First(e => e.Tipo == TipoErro.Conflito).Mensagem);
        }
        var campos = resultado.Erros
            .GroupBy(e => e.Campo)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Mensagem).ToArray());
        return Results.ValidationProblem(campos);
    }
    private static async Task<IResult> ObterAsync(Guid id, IObterClientePorIdHandler handler, CancellationToken ct)
    {
        var cliente = await handler.HandleAsync(id, ct);
        return cliente is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Nao encontrado",
                detail: "Cliente nao encontrado.")
            : Results.Ok(cliente);
    }
}
