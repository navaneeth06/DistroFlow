namespace DistroFlow.Application.Common;

// Null means "don't filter on this".
public sealed record ProductFilter(string? Search, string? Brand, string? Category);
