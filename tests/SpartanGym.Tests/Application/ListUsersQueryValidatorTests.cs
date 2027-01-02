using SpartanGym.Application.Features.Users.Queries.ListUsers;

namespace SpartanGym.Tests.Application;

public class ListUsersQueryValidatorTests
{
    private const string PageMessage = "La página debe ser un número entero mayor o igual a 1.";
    private const string PageSizeMessage = "El tamaño de página debe estar entre 1 y 100.";
    private const string SearchMessage = "La búsqueda no puede superar los 100 caracteres.";
    private const string RoleMessage = "El rol debe ser client, employee o admin.";
    private const string StatusMessage = "El estado debe ser active, inactive o pending_approval.";

    private static readonly ListUsersQueryValidator Validator = new();

    private static ListUsersQuery Query(
        string? page = null, string? pageSize = null, string? search = null, string? role = null, string? status = null) =>
        new(page, pageSize, search, role, status);

    private static void AssertResult(ListUsersQuery query, string property, string? message)
    {
        var errors = Validator.Validate(query).Errors;

        if (message is null)
        {
            Assert.Empty(errors);
            return;
        }

        var error = Assert.Single(errors);
        Assert.Equal(property, error.PropertyName);
        Assert.Equal(message, error.ErrorMessage);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("1", true)]
    [InlineData("2147483647", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("+1", false)]
    [InlineData("abc", false)]
    [InlineData("1.5", false)]
    [InlineData("2147483648", false)]
    public void Pagina(string? value, bool valid) =>
        AssertResult(Query(page: value), nameof(ListUsersQuery.Page), valid ? null : PageMessage);

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("1", true)]
    [InlineData("100", true)]
    [InlineData("0", false)]
    [InlineData("101", false)]
    [InlineData("-1", false)]
    [InlineData("abc", false)]
    [InlineData("1.5", false)]
    [InlineData("2147483647", false)]
    [InlineData("2147483648", false)]
    public void TamanioDePagina(string? value, bool valid) =>
        AssertResult(Query(pageSize: value), nameof(ListUsersQuery.PageSize), valid ? null : PageSizeMessage);

    [Fact]
    public void Busqueda_HastaCienCaracteresYaRecortada()
    {
        var limit = new string('a', 100);

        AssertResult(Query(search: limit), nameof(ListUsersQuery.Search), null);
        AssertResult(Query(search: $"   {limit}   "), nameof(ListUsersQuery.Search), null);
        AssertResult(Query(search: limit + "a"), nameof(ListUsersQuery.Search), SearchMessage);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("client", true)]
    [InlineData("employee", true)]
    [InlineData("admin", true)]
    [InlineData("Client", false)]
    [InlineData("1", false)]
    [InlineData("all", false)]
    [InlineData("client,admin", false)]
    public void Rol(string? value, bool valid) =>
        AssertResult(Query(role: value), nameof(ListUsersQuery.Role), valid ? null : RoleMessage);

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("active", true)]
    [InlineData("inactive", true)]
    [InlineData("pending_approval", true)]
    [InlineData("Active", false)]
    [InlineData("PendingApproval", false)]
    [InlineData("pending", false)]
    [InlineData("0", false)]
    [InlineData("all", false)]
    public void Estado(string? value, bool valid) =>
        AssertResult(Query(status: value), nameof(ListUsersQuery.Status), valid ? null : StatusMessage);
}
