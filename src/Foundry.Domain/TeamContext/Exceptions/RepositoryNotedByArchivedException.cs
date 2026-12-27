using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal until it is confirmed: these archived team spaces still note this repository (A2.2), which gives them nothing meanwhile. Restored,
/// they would share its APIs with the one asked for when they name it, and would not get them back when a wider binding of the settings covers it.
/// </summary>
public sealed class RepositoryNotedByArchivedException(IReadOnlyList<TeamSpaceId> spaces, bool named) : Exception(named ? Named : Covered)
{
    /// <summary>The reason code when they name the repository; the entry point picks the message.</summary>
    public const string Named = "RepositoryNotedByArchived";

    /// <summary>The reason code when a wider binding covers it.</summary>
    public const string Covered = "RepositoryCoveredByArchived";

    public IReadOnlyList<TeamSpaceId> Spaces { get; } = spaces;
}
