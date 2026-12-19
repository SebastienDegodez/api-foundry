namespace Foundry.Domain.Catalogue;

/// <summary>
/// Which teams a proposed version must notify before its merge, and of what (FR-303, NFR-02): each operation it breaks
/// (Q2: a breaking change, as <c>diff.classifier v1</c> judged it; a compatible or risky change notifies nobody), the
/// services seen calling it, and the team spaces that declare those services (Q1), with the team spaces subscribed by
/// declaration to the API or to the operation; one notice per team space, naming only the operations its services call or
/// it is subscribed to, and only its services: a team both seen and subscribed is told by its services, the traffic first. A merged version notifies nobody: the notice comes before the
/// merge.
/// </summary>
public static class ConsumerNoticing
{
    /// <summary>The notice of each team space this comparison concerns; none once merged, or when no declared service calls an operation it breaks.</summary>
    public static IReadOnlyList<TeamNotice> NoticesOf(VersionComparison comparison, OperationConsumers consumers, ServiceTeams teams, ApiSubscriptions subscriptions)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        var touched = comparison.IsMerged() ? NoticedOperations.Of([]) : comparison.BreakingOperationsCalledBy(consumers).SubscribedBy(subscriptions, comparison.Api());
        var heading = new NoticeHeading(comparison.VersionToNotice(), comparison.ComparedAt());
        return [.. touched.TeamsToNotify(teams).Select(team => new TeamNotice(team, new ConsumerNotice(heading, touched.ForTeam(team, teams))))];
    }
}
