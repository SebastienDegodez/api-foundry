namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What Kiota generates of a contract (FR-401, EP-004-S04): the paths it includes and those it excludes, each a filter of
/// Kiota (<c>/payments/{paymentId}/refunds#POST</c>). None of either: every operation.
/// </summary>
public sealed record GenerationFilters(OperationFilters Included, OperationFilters Excluded)
{
    /// <summary>No filter: the complete client.</summary>
    public static GenerationFilters None { get; } = new(OperationFilters.None, OperationFilters.None);

    /// <summary>Whether they keep the operation at this address in the client: included, or nothing is, and not excluded.</summary>
    public bool Keep(OperationAddress address) => (Included.AreNone() || Included.Name(address)) && !Excluded.Name(address);
}
