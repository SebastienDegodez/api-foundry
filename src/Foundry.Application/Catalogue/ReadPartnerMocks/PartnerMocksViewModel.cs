using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the mocks of the partners on the page of an API (FR-604): one line per company that has a mock, awaits one, or
/// still has one after a closing; and whether Microcks could be read, without which no mock is told imported nor removed.
/// </summary>
public sealed record PartnerMocksViewModel(ApiName Api, bool MicrocksRead, IReadOnlyList<PartnerMockViewModel> Mocks);

/// <summary>
/// The mock of a company: its name in Microcks, how it stands, and since when: the instant it was asked for, or that of its
/// import. What it serves is told once imported alone.
/// </summary>
public sealed record PartnerMockViewModel(string Company, string CompanyName, string Mock, PartnerMockStanding Standing, DateTimeOffset? At)
{
    /// <summary>What Microcks serves; none before the import.</summary>
    public ServedMockViewModel? Served { get; init; }
}

/// <summary>What an imported mock serves: « v2.3.0 · 14 opérations · 12 exemples vérifiés ».</summary>
public sealed record ServedMockViewModel(string Version, int Operations, int Examples);

/// <summary>How the mock of a company stands.</summary>
public enum PartnerMockStanding
{
    /// <summary>« en attente · aucun dépôt bac à sable déclaré ».</summary>
    AwaitingRepository,

    /// <summary>« en attente · workflow du dépôt bac à sable à fusionner ».</summary>
    AwaitingWorkflow,

    /// <summary>« en préparation · demandé le … ».</summary>
    Preparing,

    /// <summary>« importé · v2.3.0 · … ».</summary>
    Imported,

    /// <summary>« en cours de retrait · demandé le … ».</summary>
    Withdrawing,
}
