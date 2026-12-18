namespace Foundry.Domain.Catalogue;

/// <summary>
/// The notice a team consuming an API finds in its team space before a new version is merged (FR-303, NFR-02): the version
/// proposed, dated, and each operation it breaks that the team's services call. Names and a date only: never a number of
/// calls, a value of the traffic, nor anything of the owner team.
/// </summary>
public sealed record ConsumerNotice(NoticeHeading Heading, NoticedOperations Operations)
{
    /// <summary>Whether it is about this proposal: the same API and the same proposing pull request.</summary>
    public bool IsAbout(VersionProposal proposal) => Heading.Version.Proposal == proposal;

    /// <summary>Whether it tells what that notice tells (Q4): the same proposal and the same operations touched.</summary>
    public bool Repeats(ConsumerNotice other) => other.IsAbout(Heading.Version.Proposal) && Operations.NameTheSameAs(other.Operations);
}
