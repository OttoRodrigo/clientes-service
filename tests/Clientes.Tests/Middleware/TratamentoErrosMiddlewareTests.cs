using System.Text.Json;
using Clientes.Api.Middleware;
using Clientes.Application.Abstracoes;
using Clientes.Application.Clientes;
using Clientes.Domain;
using Clientes.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
namespace Clientes.Tests.Middleware;
public class TratamentoErrosMiddlewareTests
{
    private sealed class RepositorioQueFalha(Exception erro) : IClienteRepository
    {
        public Task AdicionarAsync(Cliente cliente, CancellationToken ct) => Task.CompletedTask;
        public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken ct) => throw erro;
        public Task<bool> ExistePorCpfAsync(string cpf, CancellationToken ct) => throw erro;
    }
    private static async Task<(int Status, JsonElement Corpo, string? ContentType)> ExecutarAsync(RequestDelegate next)
    {
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();
        var middleware = new TratamentoErrosMiddleware(next, NullLogger<TratamentoErrosMiddleware>.Instance);
        await middleware.InvokeAsync(contexto);
        contexto.Response.Body.Position = 0;
        var corpo = await JsonDocument.ParseAsync(contexto.Response.Body);
        return (contexto.Response.StatusCode, corpo.RootElement.Clone(), contexto.Response.ContentType);
    }
    [Fact]
    public async Task Repositorio_com_NpgsqlException_retorna_503_com_problemdetails()
    {
        var handler = new ObterClientePorIdHandler(new RepositorioQueFalha(new NpgsqlException("sem conexao")));
        var (status, corpo, contentType) = await ExecutarAsync(async ctx => await handler.HandleAsync(Guid.NewGuid(), ctx.RequestAborted));
        Assert.Equal(503, status);
        Assert.Equal(503, corpo.GetProperty("status").GetInt32());
        Assert.Contains("problem+json", contentType);
    }
    [Fact]
    public async Task TimeoutException_retorna_503()
    {
        var (status, _, _) = await ExecutarAsync(_ => throw new TimeoutException());
        Assert.Equal(503, status);
    }
    [Fact]
    public async Task DbUpdateException_de_conectividade_retorna_503()
    {
        var (status, _, _) = await ExecutarAsync(_ =>
            throw new DbUpdateException("falha", new NpgsqlException("sem conexao")));
        Assert.Equal(503, status);
    }
    [Fact]
    public async Task Violacao_do_indice_unico_retorna_409()
    {
        var pg = new PostgresException("duplicado", "ERROR", "ERROR", "23505");
        var (status, corpo, _) = await ExecutarAsync(_ => throw new DbUpdateException("falha", pg));
        Assert.Equal(409, status);
        Assert.Equal(409, corpo.GetProperty("status").GetInt32());
    }
    [Fact]
    public async Task Excecao_inesperada_retorna_500()
    {
        var (status, _, _) = await ExecutarAsync(_ => throw new InvalidOperationException("x"));
        Assert.Equal(500, status);
    }
}
