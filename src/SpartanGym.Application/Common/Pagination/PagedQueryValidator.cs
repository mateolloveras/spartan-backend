using FluentValidation;

namespace SpartanGym.Application.Common.Pagination;

public abstract class PagedQueryValidator<T> : AbstractValidator<T>
    where T : PagedQuery
{
    protected PagedQueryValidator()
    {
        RuleFor(x => x.Page)
            .Must(page => PagedQuery.ParsePositive(page) is not null)
                .WithMessage("La página debe ser un número entero mayor o igual a 1.")
            .When(x => x.Page is not null);

        RuleFor(x => x.PageSize)
            .Must(size => PagedQuery.ParsePositive(size) is <= PagedQuery.MaxPageSize)
                .WithMessage("El tamaño de página debe estar entre 1 y 100.")
            .When(x => x.PageSize is not null);
    }
}
