using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// One replica of Foundry, for one of its starts (FR-102, FR-103): a slug of lower-case letters, digits and hyphens,
/// starting with a letter or a digit, so that it names one document of counts and no other.
/// </summary>
public sealed record ReplicaId
{
    /// <summary>The reason given when a text is no replica.</summary>
    public const string NotAReplica = "not-a-replica";

    public ReplicaId(string value)
    {
        Value = TeamSpaceId.IsTeamSpace(value) ? value : throw new ArgumentException(NotAReplica, nameof(value));
    }

    public string Value { get; }
}
