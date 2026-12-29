using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A change of a comparison with the operation it changes, named by its <c>operationId</c> when it has one (FR-301, FR-304).</summary>
public sealed record NamedChange(OperationName Operation, OperationChange Change)
{
    /// <summary>The verb and path of the operation it changes.</summary>
    internal OperationKey Key() => Operation.Key;

    /// <summary>The operation it changes, as a mask knows it (FR-602).</summary>
    internal NamedOperation Named() => new(Operation.Key, Operation.Identifier);

    /// <summary>The field it changes, as a mask names it (FR-602); none for a change of the operation or of a whole part of it.</summary>
    internal FieldSpot? Spot() => Change.Site.Place.Spot();

    /// <summary>What it writes beside its operation and its field: the alternatives on the way to it, and its value.</summary>
    internal IEnumerable<string> Texts() => [.. Change.Site.Place.Alternatives(), Change.Site.Facet.Value.Text];

    /// <summary>The same change without its value nor an alternative on its way, when one is <paramref name="hidden"/> (FR-607, FR-609): what changed stays told.</summary>
    internal NamedChange Without(Predicate<string> hidden) => this with { Change = Change with { Site = Change.Site.Without(hidden) } };

    /// <summary>The names of its field and of those that hold it; none for a change of the operation or of a whole part of it.</summary>
    internal IEnumerable<string> FieldNames() => Spot()?.Path.Split('.') ?? [];

    /// <summary>What identifies it: its operation and its change.</summary>
    internal IEnumerable<string> Fingerprint() => [Key().Value, .. Change.Fingerprint()];
}
