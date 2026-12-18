namespace Foundry.Domain.Catalogue;

/// <summary>The heading of a notice to the consumers: the version proposed and when the comparison that found it was made (FR-303).</summary>
public sealed record NoticeHeading(NoticedVersion Version, DateTimeOffset NoticedAt)
{
    /// <summary>Whether it is about the proposal of this version (Q4).</summary>
    public bool IsAbout(NoticedVersion version) => Version.IsOfTheSameProposalAs(version);

    /// <summary>Whether both are about the same proposal (Q4).</summary>
    public bool IsAboutTheProposalOf(NoticeHeading other) => other.IsAbout(Version);
}
