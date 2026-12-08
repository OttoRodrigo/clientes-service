using Clientes.Api.Endpoints;
using Clientes.Api.Mensageria;
using Clientes.Api.Middleware;
using Clientes.Application.Abstracoes;
using Clientes.Application.Clientes;
using Clientes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddPersistencia(builder.Configuration);
builder.Services.AddScoped<ICadastrarClienteHandler, CadastrarClienteHandler>();
builder.Services.AddScoped<IObterClientePorIdHandler, ObterClientePorIdHandler>();
builder.Services.AddScoped<IPublicadorEventos, PublicadorEventosNulo>();
var app = builder.Build();
app.UseMiddleware<TratamentoErrosMiddleware>();
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ClientesDbContext>();
    await db.Database.MigrateAsync();
}
app.UseSwagger();
app.UseSwaggerUI();
app.MapClientes();
app.Run();
