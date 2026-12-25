using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPartnerMocksCommand"/> (FR-604, FR-602, FR-607), in the pass that writes the views of the partner
/// companies: for each company the platform declares and each API open to it, never one private to its owner team, the contract
/// and the verified examples without what the owner team masked, nor any example whose text names it or names a team, a
/// repository, a service or another company. Nothing is read nor written before a sandbox repository is declared.
/// A mock that cannot be written now, its contract not read yet for its version, or the names no partner reads not readable,
/// stays the last one as long as the owner team decided nothing since; otherwise it is dropped, and the sandbox repository
/// loses it: a masked part is never served for want of a new mock. Before the first pass of the catalogue nothing is known of
/// any API, and what was written stays. A pass whose inputs are those of the last one that knew them all reads no contract and
/// writes nothing (<see cref="MockInputs"/>).
/// </summary>
public sealed class ProjectPartnerMocksUseCase(
    IKeptCatalogueGateway catalogue,
    IPartnerMockProjectionSources sources,
    IKeptPartnerDecisionsGateway journal,
    IPartnerCompaniesGateway companies,
    IPartnerMockStoreGateway store)
{
    private readonly OneAtATime one = new();

    /// <summary>What the last whole pass of this replica was made from.</summary>
    private volatile MockInputs? last;

    public Task HandleAsync(ProjectPartnerMocksCommand command, CancellationToken cancellationToken) => one.RunAsync(ProjectAsync, cancellationToken);

    private async Task ProjectAsync(CancellationToken cancellationToken)
    {
        if (!await sources.HasSandboxAsync(cancellationToken) || await catalogue.ReadAsync(cancellationToken) is not { } whole)
        {
            return;
        }

        var declared = await companies.ReadAsync(cancellationToken);
        var kept = whole.SeenBy([], await catalogue.PrivateApisAsync(cancellationToken));
        var decisions = await journal.ReadAsync(cancellationToken);
        var masks = await journal.ReadMasksAsync(cancellationToken);
        var views = declared.Select(company => PartnerCatalogue.Project(company.Declared.Id, kept, decisions)).ToList();
        // Nothing open needs no name; the revision is read before what it tells of, so that a change meanwhile is seen next time.
        var opened = views.SelectMany(view => view.Apis.Select(api => new PartnerOpening(api.Name, view.Company))).ToValueList();
        var teams = opened.Count > 0 ? await sources.TeamNamesAsync(cancellationToken) : [];
        var inputs = new MockInputs(kept.ProjectedAt, await sources.ContractsRevisionAsync(cancellationToken), new MockDecisions([.. decisions], [.. masks]),
            [.. declared], opened, [.. teams ?? []]);
        if (teams is not null && inputs == last)
        {
            return;
        }

        var names = opened.Count > 0 && teams is not null ? await OpenApis.EveryNameAsync(sources, whole, declared, teams, cancellationToken) : null;
        var former = new Dictionary<PartnerCompanyId, PartnerMocks?>();
        foreach (var company in declared.Select(company => company.Declared.Id))
        {
            former[company] = await store.MocksOfAsync(company, cancellationToken);
        }

        var written = former.Keys.ToDictionary(company => company, _ => new List<PartnerMock>());
        // One API at a time: its contract is read once, whatever the number of companies it is open to.
        foreach (var name in views.SelectMany(view => view.Apis).Select(api => api.Name).Distinct())
        {
            var open = await OpenMocks.ReadAsync(sources, kept.Entries.Named(name)!, masks.InForce(name), cancellationToken);
            foreach (var view in views.Where(view => view.Find(name) is not null))
            {
                var decidedAt = PartnerMockDecisions.LastAbout(new PartnerOpening(name, view.Company), decisions, masks);
                var files = names is null ? null : open?.WrittenFor(view, names, sources);
                if (Next(former[view.Company]?.Of(name), files, name, view.Company, decidedAt, kept.ProjectedAt) is { } mock)
                {
                    written[view.Company].Add(mock);
                }
            }
        }

        foreach (var (company, mocks) in written.Select(mocks => (mocks.Key, new PartnerMocks(mocks.Value.ToValueList()))).Where(mocks => mocks.Item2 != former[mocks.Key]))
        {
            await store.WriteAsync(company, mocks, cancellationToken);
        }

        last = opened.Count > 0 && names is null ? null : inputs;
    }

    /// <summary>The mock after this pass: the same files were asked for when they were first, others by the last decision when it is newer than the last mock, else by the pass that read them.</summary>
    private static PartnerMock? Next(PartnerMock? last, PartnerMockFiles? files, ApiName api, PartnerCompanyId company, DateTimeOffset decidedAt, DateTimeOffset readAt) => (last, files) switch
    {
        (null, null) => null,
        ({ } kept, null) => kept.Dates.DecidedAt == decidedAt ? kept : null,
        ({ } kept, { } same) when kept.Files == same => kept with { Dates = kept.Dates with { DecidedAt = decidedAt } },
        ({ } kept, { } newer) when kept.Dates.DecidedAt == decidedAt => kept with { Files = newer, Dates = new PartnerMockDates(readAt, decidedAt) },
        (_, { } first) => new PartnerMock(api, PartnerMockName.Of(api, company), first, new PartnerMockDates(decidedAt, decidedAt)),
    };
}
