namespace Clientes.Application.Clientes;

public sealed record CadastrarClienteComando(string? Nome, string? Cpf, string? Email);

public sealed record ClienteDto(Guid Id, string Nome, string Cpf, string Email);
