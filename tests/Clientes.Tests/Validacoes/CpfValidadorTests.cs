using Clientes.Domain.Validacoes;

namespace Clientes.Tests.Validacoes;

public class CpfValidadorTests
{
    [Theory]
    [InlineData("52998224725")]
    [InlineData("11144477735")]
    public void EhValido_CpfValido_RetornaTrue(string cpf)
    {
        // Arrange

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.True(resultado);
    }

    [Theory]
    [InlineData("52998224724")]
    [InlineData("52998224715")]
    public void EhValido_DigitoVerificadorInvalido_RetornaFalse(string cpf)
    {
        // Arrange

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.False(resultado);
    }

    [Fact]
    public void EhValido_MenosDeOnzeDigitos_RetornaFalse()
    {
        // Arrange
        var cpf = "5299822472";

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.False(resultado);
    }

    [Fact]
    public void EhValido_MaisDeOnzeDigitos_RetornaFalse()
    {
        // Arrange
        var cpf = "529982247250";

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.False(resultado);
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("99999999999")]
    public void EhValido_DigitosIguais_RetornaFalse(string cpf)
    {
        // Arrange

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.False(resultado);
    }

    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("5299822472a")]
    public void EhValido_ComCaracteresNaoNumericos_RetornaFalse(string cpf)
    {
        // Arrange

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.False(resultado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EhValido_NuloOuVazio_RetornaFalse(string? cpf)
    {
        // Arrange

        // Act
        var resultado = CpfValidador.EhValido(cpf);

        // Assert
        Assert.False(resultado);
    }
}
