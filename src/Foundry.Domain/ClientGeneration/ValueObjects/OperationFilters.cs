namespace Foundry.Domain.ClientGeneration;

/// <summary>The filters of Kiota of one kind, those it includes or those it excludes, in their order (EP-004-S04).</summary>
public sealed class OperationFilters
{
    private readonly IReadOnlyList<OperationFilter> filters;

    public OperationFilters(IEnumerable<OperationFilter> filters)
    {
        this.filters = [.. filters];
    }

    /// <summary>No filter.</summary>
    public static OperationFilters None { get; } = new([]);

    /// <summary>The patterns, as Kiota reads them, in their order.</summary>
    public IReadOnlyList<string> Patterns() => [.. filters.Select(filter => filter.Pattern)];

    internal bool AreNone() => filters.Count == 0;

    /// <summary>Whether one of them names the operation at this address.</summary>
    internal bool Name(OperationAddress address) => filters.Any(filter => filter.Names(address));
}
