using Clientes.Application.Clientes;
using Clientes.Domain;
using Clientes.Tests.Fakes;

namespace Clientes.Tests.Handlers;

public class ObterClientePorIdHandlerTests
{
    [Fact]
    public async Task HandleAsync_ClienteExistente_RetornaDadosDoCliente()
    {
        // Arrange
        var repositorio = new ClienteRepositoryFake();
        var cliente = new Cliente("Maria Silva", "52998224725", "maria@exemplo.com");
        repositorio.Clientes.Add(cliente);
        var handler = new ObterClientePorIdHandler(repositorio);

        // Act
        var dto = await handler.HandleAsync(cliente.Id, CancellationToken.None);

        // Assert
        Assert.NotNull(dto);
        Assert.Equal(new ClienteDto(cliente.Id, "Maria Silva", "52998224725", "maria@exemplo.com"), dto);
    }

    [Fact]
    public async Task HandleAsync_ClienteInexistente_RetornaNulo()
    {
        // Arrange
        var handler = new ObterClientePorIdHandler(new ClienteRepositoryFake());

        // Act
        var dto = await handler.HandleAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.Null(dto);
    }
}
