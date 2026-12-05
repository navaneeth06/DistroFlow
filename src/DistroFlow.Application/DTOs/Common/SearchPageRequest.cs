using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Common;

// Bound from the query string: ?search=rice&page=1&pageSize=20
public class SearchPageRequest : PageRequest
{
    [StringLength(100)]
    public string? Search { get; set; }
}
