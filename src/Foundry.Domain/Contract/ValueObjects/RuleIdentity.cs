using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>A rule, or a ruleset, and its version: <c>audit.references v1</c>, <c>payments-team v3</c> (E1.9, E1.18).</summary>
public sealed record RuleIdentity
{
    /// <summary>The reason given when a rule has no identifier.</summary>
    public const string NeedsIdentifier = "rule-needs-identifier";

    /// <summary>The reason given when a rule version is below 1.</summary>
    public const string VersionStartsAtOne = "rule-version-starts-at-one";

    public RuleIdentity(string id, int version)
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException(NeedsIdentifier, nameof(id)) : id;
        Version = version >= 1 ? version : throw new ArgumentOutOfRangeException(nameof(version), VersionStartsAtOne);
    }

    public string Id { get; }

    public int Version { get; }

    /// <summary>The identity as a report cites it: <c>audit.references v1</c>.</summary>
    public string Text() => Id + " v" + Version;
}
