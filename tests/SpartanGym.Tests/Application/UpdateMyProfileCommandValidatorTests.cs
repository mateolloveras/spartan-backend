using SpartanGym.Application.Features.Users.Commands.UpdateMyProfile;

namespace SpartanGym.Tests.Application;

public class UpdateMyProfileCommandValidatorTests
{
    private const string DniMessage = "El DNI debe tener 7 u 8 dígitos.";
    private const string CharactersMessage = "El teléfono solo puede tener números, espacios, +, - y paréntesis.";
    private const string DigitsMessage = "El teléfono debe tener entre 6 y 15 dígitos.";
    private const string LengthMessage = "El teléfono no puede superar los 30 caracteres.";

    private static List<string> Errors(string? dni, string? phone) =>
        new UpdateMyProfileCommandValidator().Validate(new UpdateMyProfileCommand(dni, phone))
            .Errors.Select(e => e.ErrorMessage).ToList();

    [Theory]
    [InlineData("1234567")]
    [InlineData("12345678")]
    [InlineData("  12345678  ")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Dni_Valido(string? dni)
    {
        Assert.Empty(Errors(dni, null));
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("123456789")]
    [InlineData("12.345.678")]
    [InlineData("1234567a")]
    [InlineData("1234 567")]
    [InlineData("١٢٣٤٥٦٧")]
    public void Dni_Invalido(string dni)
    {
        Assert.Equal([DniMessage], Errors(dni, null));
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("123456789012345")]
    [InlineData("+54 (11) 2222-3333")]
    [InlineData("1-2-3-4-5-6-7-8-9-0-1-2-3-4-5 ")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Telefono_Valido(string? phone)
    {
        Assert.Empty(Errors(null, phone));
    }

    [Theory]
    [InlineData("12345", DigitsMessage)]
    [InlineData("1234567890123456", DigitsMessage)]
    [InlineData("()()()", DigitsMessage)]
    [InlineData("12345678a", CharactersMessage)]
    [InlineData("١٢٣٤٥٦", CharactersMessage)]
    [InlineData("123456                        7", LengthMessage)]
    public void Telefono_Invalido(string phone, string message)
    {
        Assert.Equal([message], Errors(null, phone));
    }

    [Fact]
    public void Telefono_LimiteDeLargo()
    {
        var thirty = "123456" + new string(')', 24);

        Assert.Empty(Errors(null, thirty));
        Assert.Equal([LengthMessage], Errors(null, thirty + ")"));
    }

    [Fact]
    public void Command_RecortaYConvierteVaciosEnNull()
    {
        var command = new UpdateMyProfileCommand(" 12345678 ", "   ");

        Assert.Equal("12345678", command.Dni);
        Assert.Null(command.Phone);
    }
}
