namespace Foundry.Domain.SharedKernel;

/// <summary>Refusal: this team space is archived (A2.2), and nothing it holds changes until it is restored, so that it comes back as it was.</summary>
public sealed class SpaceArchivedException(TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceArchived";

    public TeamSpaceId Space { get; } = space;
}
