using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Clientes.Api.Middleware;
public sealed class TratamentoErrosMiddleware(RequestDelegate next, ILogger<TratamentoErrosMiddleware> logger)
{
    private const string ViolacaoUnicidade = "23505";
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            await EscreverProblemaAsync(context, ex);
        }
    }
    private async Task EscreverProblemaAsync(HttpContext context, Exception ex)
    {
        var (status, titulo, detalhe) = Classificar(ex);
        if (status >= 500)
        {
            logger.LogError(ex, "Falha ao processar {Metodo} {Caminho}.", context.Request.Method, context.Request.Path);
        }
        var problema = new ProblemDetails
        {
            Status = status,
            Title = titulo,
            Detail = detalhe,
            Instance = context.Request.Path
        };
        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
    }
    internal static (int Status, string Titulo, string Detalhe) Classificar(Exception ex)
    {
        var raiz = ex is DbUpdateException ? ex.InnerException ?? ex : ex;
        if (raiz is PostgresException { SqlState: ViolacaoUnicidade })
        {
            return (StatusCodes.Status409Conflict, "Conflito", "CPF ja cadastrado.");
        }
        if (raiz is NpgsqlException and not PostgresException || raiz is TimeoutException)
        {
            return (StatusCodes.Status503ServiceUnavailable, "Servico indisponivel",
                "Banco de dados indisponivel. Tente novamente em instantes.");
        }
        return (StatusCodes.Status500InternalServerError, "Erro interno", "Erro inesperado ao processar a requisicao.");
    }
}
