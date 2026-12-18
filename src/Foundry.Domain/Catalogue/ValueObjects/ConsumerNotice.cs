namespace Foundry.Domain.Catalogue;

/// <summary>
/// The notice a team consuming an API finds in its team space before a new version is merged (FR-303, NFR-02): the version
/// proposed, dated, and each operation it breaks that the team's services call. Names and a date only: never a number of
/// calls, a value of the traffic, nor anything of the owner team.
/// </summary>
public sealed record ConsumerNotice(NoticeHeading Heading, NoticedOperations Operations)
{
    /// <summary>When the comparison that found the version proposed was made.</summary>
    public DateTimeOffset NoticedAt() => Heading.NoticedAt;

    /// <summary>Whether both are about the same proposal: the same API and the same proposing pull request.</summary>
    public bool IsAboutTheProposalOf(ConsumerNotice other) => other.HasTheProposalOf(Heading);

    /// <summary>Whether it tells what that notice tells (Q4): the same proposal and the same operations touched.</summary>
    public bool Repeats(ConsumerNotice other) => IsAboutTheProposalOf(other) && other.NamesTheSameOperationsAs(Operations);

    private bool HasTheProposalOf(NoticeHeading heading) => Heading.IsAboutTheProposalOf(heading);

    private bool NamesTheSameOperationsAs(NoticedOperations operations) => Operations.NameTheSameAs(operations);
}
