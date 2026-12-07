using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Where an audited contract comes from (E1.1, E1.19): its source and its artifact, the file name Microcks gives the
/// contract or the path of the file, as a SARIF report locates it.
/// </summary>
public sealed record ContractOrigin
{
    /// <summary>The reason given when an origin names no artifact.</summary>
    public const string NeedsArtifact = "origin-needs-artifact";

    public ContractOrigin(SourceKind source, string artifact)
    {
        Source = source;
        Artifact = string.IsNullOrWhiteSpace(artifact) ? throw new ArgumentException(NeedsArtifact, nameof(artifact)) : artifact;
    }

    public SourceKind Source { get; }

    public string Artifact { get; }

    /// <summary>The key of the contract in its team space: <c>microcks:Order API-1.3.yaml</c>, <c>git:openapi.yaml</c>.</summary>
    public string Key() => Source.Identifier + ":" + Artifact;
}
