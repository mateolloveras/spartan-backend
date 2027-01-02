using Microsoft.EntityFrameworkCore;
using SpartanGym.Domain.Common;

namespace SpartanGym.Infrastructure.Persistence;

public static class PagingExtensions
{
    // El orden tiene que terminar en una columna única para que las páginas no se solapen
    public static async Task<(IReadOnlyList<T> Items, int TotalCount)> ToPageAsync<T>(
        this IQueryable<T> filtered,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var totalCount = await filtered.CountAsync(cancellationToken);
        if (page.Offset >= totalCount)
            return ([], totalCount);

        var items = await orderBy(filtered)
            .Skip((int)page.Offset)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
