namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A versioned algorithm of the catalogue, written <c>boundary.values v1</c> (E1.12, PRD §8): an identifier and a
/// version from 1.
/// </summary>
public sealed record AlgorithmReference
{
    /// <summary>The reason given when the identifier is blank.</summary>
    public const string MissingIdentifier = "algorithm-needs-an-identifier";

    /// <summary>The reason given when the version is below 1.</summary>
    public const string VersionBelowOne = "algorithm-version-starts-at-1";

    public AlgorithmReference(string id, int version)
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException(MissingIdentifier, nameof(id)) : id;
        Version = version < 1 ? throw new ArgumentOutOfRangeException(nameof(version), version, VersionBelowOne) : version;
    }

    public string Id { get; }

    public int Version { get; }

    /// <summary>The reference as the PRD writes it: <c>boundary.values v1</c>.</summary>
    public string Text() => Id + " v" + Version;
}
