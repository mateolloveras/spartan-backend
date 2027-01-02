using MediatR;
using SpartanGym.Application.Common;
using SpartanGym.Application.Common.Pagination;
using SpartanGym.Domain.Common;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users.Queries.ListUsers;

public record ListUsersQuery(string? Page, string? PageSize, string? Search, string? Role, string? Status)
    : PagedQuery(Page, PageSize), IRequest<PagedResult<UserListItemResponse>>
{
    public string? Search { get; } = Search.TrimToNull();
    public string? Role { get; } = Role.TrimToNull();
    public string? Status { get; } = Status.TrimToNull();
}

public class ListUsersQueryHandler : IRequestHandler<ListUsersQuery, PagedResult<UserListItemResponse>>
{
    private readonly IUserRepository _users;

    public ListUsersQueryHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<PagedResult<UserListItemResponse>> Handle(
        ListUsersQuery request, CancellationToken cancellationToken)
    {
        var criteria = new UserSearchCriteria(
            UserSearchParser.Parse(request.Search),
            SnakeCaseEnum.Parse<UserRole>(request.Role),
            SnakeCaseEnum.Parse<UserStatus>(request.Status));
        var page = request.ToPageRequest();

        var (items, totalCount) = await _users.SearchAsync(criteria, page, cancellationToken);

        return new PagedResult<UserListItemResponse>(
            items.Select(UserListItemResponse.From).ToList(), page.Number, page.Size, totalCount);
    }
}
