using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Common;

// Bound from the query string: ?page=2&pageSize=50
public class PageRequest
{
    [Range(1, 10_000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
