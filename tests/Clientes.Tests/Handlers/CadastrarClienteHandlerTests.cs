using Clientes.Application.Clientes;
using Clientes.Application.Comum;
using Clientes.Domain;
using Clientes.Tests.Fakes;

namespace Clientes.Tests.Handlers;

public class CadastrarClienteHandlerTests
{
    private const string CpfValido = "52998224725";

    private readonly ClienteRepositoryFake _repositorio = new();
    private readonly PublicadorEventosFake _publicador = new();
    private readonly UnitOfWorkFake _unitOfWork = new();

    private CadastrarClienteHandler CriarHandler() => new(_repositorio, _publicador, _unitOfWork);

    [Fact]
    public async Task HandleAsync_DadosValidos_GravaClientePublicaEventoEConfirma()
    {
        // Arrange
        var handler = CriarHandler();
        var comando = new CadastrarClienteComando("Maria Silva", CpfValido, "maria@exemplo.com");

        // Act
        var resultado = await handler.HandleAsync(comando, CancellationToken.None);

        // Assert
        Assert.True(resultado.Sucesso);
        var cliente = Assert.Single(_repositorio.Clientes);
        Assert.Equal(resultado.Valor, cliente.Id);
        Assert.Equal("Maria Silva", cliente.Nome);
        Assert.Equal(CpfValido, cliente.Cpf);
        Assert.Equal("maria@exemplo.com", cliente.Email);
        Assert.Same(cliente, Assert.Single(_publicador.Publicados));
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task HandleAsync_TodosCamposEmBrancoOuNulos_ListaTodosOsCamposENaoGrava(string? valor)
    {
        // Arrange
        var handler = CriarHandler();
        var comando = new CadastrarClienteComando(valor, valor, valor);

        // Act
        var resultado = await handler.HandleAsync(comando, CancellationToken.None);

        // Assert
        Assert.False(resultado.Sucesso);
        Assert.All(resultado.Erros, e => Assert.Equal(TipoErro.Validacao, e.Tipo));
        Assert.Equal(["cpf", "email", "nome"], resultado.Erros.Select(e => e.Campo).Order().ToArray());
        AssertNadaGravado();
    }

    [Fact]
    public async Task HandleAsync_CpfEEmailInvalidosComNomeAusente_AcumulaOsTresErros()
    {
        // Arrange
        var handler = CriarHandler();
        var comando = new CadastrarClienteComando(" ", "11111111111", "sem-arroba");

        // Act
        var resultado = await handler.HandleAsync(comando, CancellationToken.None);

        // Assert
        Assert.False(resultado.Sucesso);
        Assert.Equal(["cpf", "email", "nome"], resultado.Erros.Select(e => e.Campo).Order().ToArray());
        AssertNadaGravado();
    }

    [Fact]
    public async Task HandleAsync_CpfJaCadastrado_RetornaConflitoSemAlterarClienteExistente()
    {
        // Arrange
        var existente = new Cliente("Joao Souza", CpfValido, "joao@exemplo.com");
        _repositorio.Clientes.Add(existente);
        var handler = CriarHandler();
        var comando = new CadastrarClienteComando("Outra Pessoa", CpfValido, "outra@exemplo.com");

        // Act
        var resultado = await handler.HandleAsync(comando, CancellationToken.None);

        // Assert
        Assert.False(resultado.Sucesso);
        var erro = Assert.Single(resultado.Erros);
        Assert.Equal(TipoErro.Conflito, erro.Tipo);
        Assert.Equal("cpf", erro.Campo);
        var unico = Assert.Single(_repositorio.Clientes);
        Assert.Same(existente, unico);
        Assert.Equal("Joao Souza", unico.Nome);
        Assert.Equal("joao@exemplo.com", unico.Email);
        Assert.Empty(_publicador.Publicados);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    private void AssertNadaGravado()
    {
        Assert.Empty(_repositorio.Clientes);
        Assert.Empty(_publicador.Publicados);
        Assert.Equal(0, _unitOfWork.Commits);
    }
}
