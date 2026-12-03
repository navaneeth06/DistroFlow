using DistroFlow.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Persistence;

public static class QueryableExtensions
{
    // The query must be ordered, otherwise rows can move between pages.
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }
}
