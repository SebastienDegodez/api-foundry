using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The APIs an administrator may delete, by name, those deleted, the most recent first, and every decision, the most recent first (A2.9).</summary>
public sealed record DeletedApisViewModel(
    IReadOnlyList<DeletableApiViewModel> Apis, IReadOnlyList<DeletedApiViewModel> Deleted, IReadOnlyList<ApiDeletionDecisionViewModel> Decisions);

/// <summary>An API of the catalogue: its version in force, and the partner companies that read it and would lose it.</summary>
public sealed record DeletableApiViewModel(string Api, string Version, IReadOnlyList<OutsideReaderViewModel> Partners);

/// <summary>
/// An API deleted: the version Microcks holds now, that of the last import, none once it holds the API no more; the team spaces that own it,
/// or did when it was deleted once Microcks lost it, none without owner; who deleted it and when; and the partner companies that will read it again once it is restored.
/// </summary>
public sealed record DeletedApiViewModel(
    string Api, string? Version, IReadOnlyList<string> Teams, string Person, DateTimeOffset At, IReadOnlyList<OutsideReaderViewModel> Partners);

/// <summary>A partner company that reads an API: its slug, which a confirmation gives back, and its name.</summary>
public sealed record OutsideReaderViewModel(string Company, string Name)
{
    internal static IReadOnlyList<OutsideReaderViewModel> Of(IReadOnlyList<NamedPartner> partners) =>
        [.. partners.Select(partner => new OutsideReaderViewModel(partner.Company.Value, partner.Name))];
}

/// <summary>One decision: who, when, which API, and whether it deleted the API or restored it.</summary>
public sealed record ApiDeletionDecisionViewModel(string Person, DateTimeOffset At, string Api, bool Deleted)
{
    internal static ApiDeletionDecisionViewModel Of(ApiDeletionDecision decision)
    {
        var ((step, (api, _)), (person, at)) = decision;
        return new(person, at, api.Value, step == ApiDeletionStep.Deletion);
    }
}
