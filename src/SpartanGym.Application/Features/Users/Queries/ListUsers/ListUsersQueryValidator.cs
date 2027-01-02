using FluentValidation;
using SpartanGym.Application.Common;
using SpartanGym.Application.Common.Pagination;
using SpartanGym.Domain.Enums;

namespace SpartanGym.Application.Features.Users.Queries.ListUsers;

public class ListUsersQueryValidator : PagedQueryValidator<ListUsersQuery>
{
    private const int SearchMaxLength = 100;

    public ListUsersQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(SearchMaxLength).WithMessage("La búsqueda no puede superar los 100 caracteres.");

        RuleFor(x => x.Role)
            .Must(role => SnakeCaseEnum.Parse<UserRole>(role) is not null)
                .WithMessage("El rol debe ser client, employee o admin.")
            .When(x => x.Role is not null);

        RuleFor(x => x.Status)
            .Must(status => SnakeCaseEnum.Parse<UserStatus>(status) is not null)
                .WithMessage("El estado debe ser active, inactive o pending_approval.")
            .When(x => x.Status is not null);
    }
}
