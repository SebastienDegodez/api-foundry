using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What was decided of the mock of a company: whether the API is open to it, and the instant of the last decision that changes
/// the mock, or that took it away.
/// </summary>
internal sealed record DecidedMock(PartnerCompany Company, PartnerMockName Name, bool Open, DateTimeOffset DecidedAt)
{
    /// <summary>What was decided for this company; none before the first opening, of which nothing was ever served.</summary>
    internal static DecidedMock? Of(PartnerCompany company, PartnerOpening opening, PartnerDecisions decisions, PartnerMaskDecisions masks, VisibilityDecisions visibility)
    {
        if (decisions.LastAbout(opening) is not { } last)
        {
            return null;
        }

        var name = PartnerMockName.Of(opening.Api, opening.Company);
        return (last.Opens, visibility.Current) switch
        {
            (true, ApiVisibility.Private) => new(company, name, false, visibility.Last().Trace.At),
            (true, _) => new(company, name, true, PartnerMockDecisions.LastAbout(opening, decisions, masks)),
            _ => new(company, name, false, last.Trace.At),
        };
    }

    /// <summary>
    /// How the mock stands (Q2): imported when Microcks serves this one version of it alone, with the contract last written, by its
    /// print, and as many examples, and nothing was decided since; in preparation otherwise. A mock taken away is told so as
    /// long as Microcks serves it, or does not tell; then there is no line.
    /// </summary>
    internal PartnerMockViewModel? StandingNow(PartnerMock? written, IReadOnlyList<ServedPartnerMock>? served)
    {
        var versions = served?.Where(mock => mock.Name == Name).ToList();
        if (!Open)
        {
            return versions is { Count: 0 } ? null : Standing(PartnerMockStanding.Withdrawing, DecidedAt);
        }

        if (written is null || written.Dates.DecidedAt != DecidedAt)
        {
            return Standing(PartnerMockStanding.Preparing, DecidedAt);
        }

        return versions is [var imported] && Serves(imported, written.Files)
            ? Standing(PartnerMockStanding.Imported, imported.ImportedAt) with { Served = new(imported.Version.Value, written.Files.Counts.Operations, imported.Examples) }
            : Standing(PartnerMockStanding.Preparing, written.Dates.RequestedAt);
    }

    internal PartnerMockViewModel Standing(PartnerMockStanding standing, DateTimeOffset? at) => new(Company.Id.Value, Company.Name, Name.Value, standing, at);

    /// <summary>The same, waiting for a person to merge the workflow when it was only in preparation.</summary>
    internal static PartnerMockViewModel AwaitingWorkflow(PartnerMockViewModel mock) =>
        mock.Standing == PartnerMockStanding.Preparing ? mock with { Standing = PartnerMockStanding.AwaitingWorkflow, At = null } : mock;

    private static bool Serves(ServedPartnerMock imported, PartnerMockFiles files) =>
        imported.Version == files.Version && imported.Contract == PartnerMockPrint.Of(files.Contract) && imported.Examples == files.Counts.Examples;
}
