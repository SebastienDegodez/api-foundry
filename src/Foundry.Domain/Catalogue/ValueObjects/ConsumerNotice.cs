namespace Foundry.Domain.Catalogue;

/// <summary>
/// The notice a team consuming an API finds in its team space before a new version is merged (FR-303, NFR-02): the version
/// proposed, dated, and each operation it breaks that the team's services call. Names and a date only: never a number of
/// calls, a value of the traffic, nor anything of the owner team.
/// </summary>
public sealed record ConsumerNotice(NoticeHeading Heading, NoticedOperations Operations);
