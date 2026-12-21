namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What Kiota generates of a contract (FR-401, EP-004-S04): the paths it includes and those it excludes, each a pattern of
/// Kiota (<c>/payments/{paymentId}/refunds#POST</c>). None of either: every operation.
/// </summary>
public sealed record GenerationFilters(IReadOnlyList<string> Included, IReadOnlyList<string> Excluded)
{
    /// <summary>No filter: the complete client.</summary>
    public static GenerationFilters None { get; } = new([], []);
}
