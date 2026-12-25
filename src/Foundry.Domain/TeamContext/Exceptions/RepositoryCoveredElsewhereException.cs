using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal until it is confirmed: these team spaces own this repository by a wider binding of the settings, every repository of
/// an owner for example, and would lose its APIs to the one asked for, since the narrowest binding wins (A2.8).
/// </summary>
public sealed class RepositoryCoveredElsewhereException(RepositoryName repository, IReadOnlyList<TeamSpaceId> owners) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryCoveredElsewhere";

    public RepositoryName Repository { get; } = repository;

    public IReadOnlyList<TeamSpaceId> Owners { get; } = owners;
}
