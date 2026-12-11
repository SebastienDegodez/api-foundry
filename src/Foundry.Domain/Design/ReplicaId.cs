using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One replica of Foundry, for one of its starts, which identifies its traffic counts within a team space (FR-102,
/// FR-103): a slug, so that it names one document of counts and no other.
/// </summary>
public sealed record ReplicaId
{
    /// <summary>The reason given when a text is no replica.</summary>
    public const string NotAReplica = "not-a-replica";

    public ReplicaId(string value)
    {
        Value = Slug.IsSlug(value) ? value : throw new ArgumentException(NotAReplica, nameof(value));
    }

    public string Value { get; }
}
