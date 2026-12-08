using Clientes.Domain.Validacoes;

namespace Clientes.Tests.Validacoes;

public class EmailValidadorTests
{
    [Theory]
    [InlineData("maria@exemplo.com")]
    [InlineData("maria.silva+teste@mail.exemplo.com.br")]
    public void EhValido_EmailValido_RetornaTrue(string email)
    {
        // Arrange

        // Act
        var resultado = EmailValidador.EhValido(email);

        // Assert
        Assert.True(resultado);
    }

    [Fact]
    public void EhValido_SemArroba_RetornaFalse()
    {
        // Arrange
        var email = "mariaexemplo.com";

        // Act
        var resultado = EmailValidador.EhValido(email);

        // Assert
        Assert.False(resultado);
    }

    [Theory]
    [InlineData("maria@")]
    [InlineData("maria@exemplo")]
    [InlineData("maria@.com")]
    [InlineData("@exemplo.com")]
    [InlineData("maria@@exemplo.com")]
    [InlineData("maria silva@exemplo.com")]
    public void EhValido_SemDominioOuFormatoInvalido_RetornaFalse(string email)
    {
        // Arrange

        // Act
        var resultado = EmailValidador.EhValido(email);

        // Assert
        Assert.False(resultado);
    }

    [Fact]
    public void EhValido_Com254Caracteres_RetornaTrue()
    {
        // Arrange
        var email = new string('a', 254 - "@exemplo.com".Length) + "@exemplo.com";

        // Act
        var resultado = EmailValidador.EhValido(email);

        // Assert
        Assert.Equal(254, email.Length);
        Assert.True(resultado);
    }

    [Fact]
    public void EhValido_Com255Caracteres_RetornaFalse()
    {
        // Arrange
        var email = new string('a', 255 - "@exemplo.com".Length) + "@exemplo.com";

        // Act
        var resultado = EmailValidador.EhValido(email);

        // Assert
        Assert.Equal(255, email.Length);
        Assert.False(resultado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EhValido_NuloOuVazio_RetornaFalse(string? email)
    {
        // Arrange

        // Act
        var resultado = EmailValidador.EhValido(email);

        // Assert
        Assert.False(resultado);
    }
}
