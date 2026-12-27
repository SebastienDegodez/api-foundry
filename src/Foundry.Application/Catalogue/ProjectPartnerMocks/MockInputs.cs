using System.Globalization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// All that the mocks of the partners are made from, told without the contracts nor the operations themselves (FR-604): the pass
/// of the catalogue and the verified examples it keeps, the revision of the contracts, what the owner teams decided, the
/// companies and all their names, what is open to them, and the names of the teams. Two passes with the same
/// <see cref="Print"/> write the same mocks, whichever the replica.
/// </summary>
internal sealed record MockInputs(
    InternalCatalogue Kept, string Contracts, MockDecisions Decided, PartnerCompanies Companies, IReadOnlyList<PartnerOpening> Opened, IReadOnlyList<string> Teams)
{
    /// <summary>The APIs deleted from the catalogue (A2.9), whose mocks stay as they are: a restoration alone, without a new pass, writes them again.</summary>
    internal IReadOnlySet<ApiName> Deleted { get; init; } = new HashSet<ApiName>();

    /// <summary>What is kept beside the mocks: the print of one line per input, each under what it is.</summary>
    internal PartnerMockPrint Print() => PartnerMockPrint.Of(string.Join('\n',
    [
        "read " + At(Kept.ProjectedAt),
        "contracts " + Contracts,
        .. Decided.Openings.Select(decision => At(decision.Trace.At) + " " + decision.Move),
        .. Decided.Masks.Select(decision => At(decision.Trace.At) + " " + decision.Move),
        .. Companies.Select(company => company.Declared).Select(company => $"company {company.Id.Text} {company.Portal.Name} {string.Join(' ', company.Portal.Addresses.Select(address => address.Value))}"),
        .. Companies.Journal.Select(decision => "company decided " + decision.By.Id.Text),
        .. Opened.Select(opening => $"open {opening.Company.Text} {opening.Api.Value}"),
        .. Opened.Select(opening => opening.Api).Distinct().SelectMany(api => PartnerExamples.VerifiedIn(Kept.Entries.Named(api)!.Examples).All.Select(example => $"verified {api.Value} {example.Example}")),
        .. Deleted.Select(api => api.Value).Order(StringComparer.Ordinal).Select(api => "deleted " + api),
        .. Teams.Select(team => "team " + team),
    ]));

    private static string At(DateTimeOffset instant) => instant.UtcTicks.ToString(CultureInfo.InvariantCulture);
}

/// <summary>What the owner teams decided for the partners: the openings and closings, and the masks.</summary>
internal sealed record MockDecisions(PartnerDecisions Openings, PartnerMaskDecisions Masks);
