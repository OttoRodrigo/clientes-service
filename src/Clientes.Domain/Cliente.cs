namespace Clientes.Domain;

public sealed class Cliente
{
    private Cliente()
    {
        Nome = string.Empty;
        Cpf = string.Empty;
        Email = string.Empty;
    }

    public Cliente(string nome, string cpf, string email)
    {
        Id = Guid.NewGuid();
        Nome = nome;
        Cpf = cpf;
        Email = email;
        CriadoEm = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Nome { get; private set; }
    public string Cpf { get; private set; }
    public string Email { get; private set; }
    public DateTime CriadoEm { get; private set; }
}
