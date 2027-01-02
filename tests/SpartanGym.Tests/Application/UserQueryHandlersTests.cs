using SpartanGym.Application.Features.Users;
using SpartanGym.Application.Features.Users.Queries.GetUser;
using SpartanGym.Application.Features.Users.Queries.GetUsersSummary;
using SpartanGym.Application.Features.Users.Queries.ListUsers;
using SpartanGym.Domain.Common;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Application;

public class UserQueryHandlersTests
{
    private readonly FakeUserStore _store = new();

    private UserEntity Seed(string key, params UserRole[] roles) =>
        _store.Seed(UserEntity.Register(
            $"sub-{key}", $"{key}@spartan-gym.test", "Ana", "Paz", roles, FixedTimeProvider.Start));

    private ListUsersQueryHandler ListHandler() => new(_store);

    [Fact]
    public async Task Listado_ValoresPorDefecto()
    {
        var result = await ListHandler().Handle(new ListUsersQuery(null, " ", "", null, null), default);

        Assert.Equal((1, 20, 0), (result.Page, result.PageSize, result.TotalCount));
        Assert.Empty(result.Items);
        Assert.Equal(new PageRequest(1, 20), _store.LastPage);
        Assert.Empty(_store.LastCriteria!.Terms);
        Assert.Null(_store.LastCriteria.Role);
        Assert.Null(_store.LastCriteria.Status);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Listado_EntregaCriteriosYMapea()
    {
        Seed("a", UserRole.Client);
        var second = Seed("b", UserRole.Admin);
        Seed("c");

        var result = await ListHandler().Handle(
            new ListUsersQuery("2", "1", " ana ML-7 ", "admin", "pending_approval"), default);

        Assert.Equal((2, 1, 3), (result.Page, result.PageSize, result.TotalCount));
        Assert.Equal(UserListItemResponse.From(second), Assert.Single(result.Items));
        Assert.Equal(
            new UserListItemResponse(
                second.Id, 2, "Ana", "Paz", "b@spartan-gym.test", UserRole.Admin, UserStatus.Active),
            result.Items[0]);
        Assert.Equal([new UserSearchTerm("ana", null), new UserSearchTerm("ML-7", 7)], _store.LastCriteria!.Terms);
        Assert.Equal(UserRole.Admin, _store.LastCriteria.Role);
        Assert.Equal(UserStatus.PendingApproval, _store.LastCriteria.Status);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Ficha_DevuelveElUsuario()
    {
        var user = Seed("a", UserRole.Employee);

        var result = await new GetUserQueryHandler(_store).Handle(new GetUserQuery(user.Id), default);

        Assert.Equal(
            new UserDetailResponse(
                user.Id, 1, "Ana", "Paz", "a@spartan-gym.test", null, null, UserRole.Employee, UserStatus.Active),
            result);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Ficha_Inexistente_404()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => new GetUserQueryHandler(_store).Handle(new GetUserQuery(Guid.NewGuid()), default));

        Assert.Equal(UserErrors.UserNotFound, ex.Message);
    }

    [Fact]
    public async Task Resumen_CuentaSoloPendientes()
    {
        var handler = new GetUsersSummaryQueryHandler(_store);
        Seed("a", UserRole.Client);

        Assert.Equal(0, (await handler.Handle(new GetUsersSummaryQuery(), default)).PendingApprovalCount);

        Seed("b");
        Seed("c");

        Assert.Equal(2, (await handler.Handle(new GetUsersSummaryQuery(), default)).PendingApprovalCount);
        Assert.Equal(0, _store.SaveCount);
    }
}
