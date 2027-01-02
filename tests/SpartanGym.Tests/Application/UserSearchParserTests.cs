using SpartanGym.Application.Features.Users;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Tests.Application;

public class UserSearchParserTests
{
    [Theory]
    [InlineData("482", 482)]
    [InlineData("00482", 482)]
    [InlineData("ML-482", 482)]
    [InlineData("ml-00482", 482)]
    [InlineData("ml00482", 482)]
    [InlineData("Ml482", 482)]
    [InlineData("ML-48", 48)]
    [InlineData("000000000000000000000000000482", 482)]
    [InlineData("123456789012345678901234567890", null)]
    [InlineData("482a", null)]
    [InlineData("ML--482", null)]
    [InlineData("-482", null)]
    [InlineData("ML-", null)]
    [InlineData("٤٨٢", null)]
    public void NumeroDeSocio(string word, int? expected)
    {
        var term = Assert.Single(UserSearchParser.Parse(word));

        Assert.Equal(new UserSearchTerm(word, expected), term);
    }

    [Fact]
    public void PrefijoSeparado_SonPalabrasSueltas()
    {
        Assert.Equal(
            [new("ML", null), new("-", null), new("482", 482)],
            UserSearchParser.Parse("ML - 482"));
    }

    [Fact]
    public void SeparaPorEspaciosTabsYSaltos()
    {
        Assert.Equal(
            ["juan", "pérez", "paz"],
            UserSearchParser.Parse("juan   pérez\t\npaz").Select(t => t.Text));
    }

    [Fact]
    public void ByteNulo_SeReemplaza()
    {
        var term = Assert.Single(UserSearchParser.Parse("a\0b"));

        Assert.Equal("a\uFFFDb", term.Text);
    }

    [Fact]
    public void SinBusqueda_NoHayPalabras() => Assert.Empty(UserSearchParser.Parse(null));
}
