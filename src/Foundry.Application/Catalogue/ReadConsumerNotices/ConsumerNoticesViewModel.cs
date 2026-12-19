using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Read model of the notices to the consumers of a team space (FR-303), the most recent first.</summary>
public sealed record ConsumerNoticesViewModel(IReadOnlyList<ConsumerNoticeViewModel> Notices);

/// <summary>
/// One notice: the API, the version in force and the version proposed, when the comparison found the change, and the
/// operations it breaks that the team's services call. Names and a date only (NFR-02).
/// </summary>
public sealed record ConsumerNoticeViewModel(string Api, string CurrentVersion, string ProposedVersion, DateTimeOffset NoticedAt, IReadOnlyList<NoticedOperationViewModel> Operations)
{
    /// <summary>The notice of this team space as its Overview shows it.</summary>
    public static ConsumerNoticeViewModel Of(ConsumerNotice notice, TeamSpaceId team)
    {
        var ((proposal, versions), noticedAt) = notice.Heading;
        return new(proposal.Api.Value, versions.Current.Value, versions.Proposed.Value, noticedAt,
            [.. notice.Operations.Select(operation => new NoticedOperationViewModel(operation.Operation.Shown(), [.. operation.Services.Select(service => service.Text)])
            {
                SubscribedTeam = operation.IsSubscribedOnly() ? team.Value : null,
            })]);
    }
}

/// <summary>An operation a notice names, its <c>operationId</c> or its verb and path, and the services of the team that call it.</summary>
public sealed record NoticedOperationViewModel(string Operation, IReadOnlyList<string> Services)
{
    /// <summary>The team space, when it is told of the operation by its subscription only: no service of it is seen calling it (FR-303).</summary>
    public string? SubscribedTeam { get; init; }
}
