using Foundry.Api.Shared;
using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The notices to the consumers of the team space of the caller as JSON (FR-303, NFR-02): per notice the API, the version in
/// force, the version proposed, when the comparison found the change, and each operation it breaks with the services of the
/// team that call it; names and a date only.
/// </summary>
internal sealed record ConsumerNoticesView(IReadOnlyList<ConsumerNoticeView> Notices, PageView Page)
{
    public static ConsumerNoticesView Of(ConsumerNoticesViewModel notices, Paging paging)
    {
        var (rows, page) = paging.Cut(notices.Notices);
        return new([.. rows.Select(notice => new ConsumerNoticeView(notice.Api, notice.CurrentVersion, notice.ProposedVersion, notice.NoticedAt,
            [.. notice.Operations.Select(operation => new NoticedOperationView(operation.Operation, operation.Services, operation.SubscribedTeam))]))], page);
    }
}

/// <summary>One notice, as JSON.</summary>
internal sealed record ConsumerNoticeView(string Api, string CurrentVersion, string ProposedVersion, DateTimeOffset NoticedAt, IReadOnlyList<NoticedOperationView> Operations);

/// <summary>An operation a notice names, the services of the team that call it, and the team when it is told by subscription only, as JSON.</summary>
internal sealed record NoticedOperationView(string Operation, IReadOnlyList<string> Services, string? SubscribedTeam);
