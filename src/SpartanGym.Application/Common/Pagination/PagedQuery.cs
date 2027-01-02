using System.Globalization;
using SpartanGym.Domain.Common;

namespace SpartanGym.Application.Common.Pagination;

// Los valores llegan como texto para que los errores salgan en español y por parámetro
public abstract record PagedQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    protected PagedQuery(string? page, string? pageSize)
    {
        Page = page.TrimToNull();
        PageSize = pageSize.TrimToNull();
    }

    public string? Page { get; }
    public string? PageSize { get; }

    // Solo después de validar
    public PageRequest ToPageRequest() =>
        new(ParsePositive(Page) ?? DefaultPage, ParsePositive(PageSize) ?? DefaultPageSize);

    public static int? ParsePositive(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 1
            ? number
            : null;
}
