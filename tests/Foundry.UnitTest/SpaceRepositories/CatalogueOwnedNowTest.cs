using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.SpaceRepositories;

/// <summary>
/// The catalogue read between two passes (A2.8): each API is owned by the teams the repositories of its importers belong to at that
/// moment, by the same rule as the pass, and by nobody Foundry can name while the journal of the repositories cannot be read.
/// </summary>
public sealed class CatalogueOwnedNowTest : IDisposable
{
    private static readonly RepositoryName Payments = new(Forge.GitHub, "acme/payments-api");
    private static readonly RepositoryName Shared = new(Forge.GitHub, "acme/shared-api");
    private static readonly RepositoryName Lost = new(Forge.AzureDevOps, "contoso/Payments/order-api");
    private static readonly ApiOwner Checkout = ApiOwner.Of([new TeamSpaceId("checkout")]);
    private static readonly ApiOwner Paiements = ApiOwner.Of([new TeamSpaceId("paiements")]);

    private readonly Assigned assigned = new();
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-catalogue-owned-").FullName;

    [Fact]
    public async Task An_API_belongs_to_the_teams_of_the_repositories_its_importers_read_now()
    {
        await PassAsync();

        await AttachAsync(Shared);

        Assert.Equal(
            [("acme-payments", Paiements, Shared), ("kept-before", Checkout, null), ("lost-orders", ApiOwner.Common(), null), ("traffic-only", Checkout, null)],
            await ReadAsync());
    }

    [Fact]
    public async Task An_API_whose_importer_lost_a_repository_attached_since_has_an_unknown_owner()
    {
        await PassAsync();

        await AttachAsync(Lost);

        Assert.Equal(("lost-orders", ApiOwner.Unknown(), null), (await ReadAsync())[2]);
    }

    [Fact]
    public async Task An_API_assigned_belongs_to_its_space_whatever_its_repositories_and_one_without_contract_stays_with_its_team()
    {
        await PassAsync();
        foreach (var api in new[] { "acme-payments", "kept-before", "lost-orders", "traffic-only" })
        {
            assigned.Give(api, "livraison");
        }

        await AttachAsync(Lost);

        var livraison = ApiOwner.Of([new TeamSpaceId("livraison")]);
        Assert.Equal(
            [("acme-payments", livraison, null), ("kept-before", livraison, null), ("lost-orders", livraison, null), ("traffic-only", Checkout, null)],
            await ReadAsync());
    }

    [Fact]
    public async Task A_journal_that_cannot_be_read_leaves_the_owner_of_every_imported_API_unknown()
    {
        await PassAsync();
        await AttachAsync(Payments);
        await File.AppendAllTextAsync(Path.Combine(folder, ".access", "repositories.jsonl"), "null\n", Token);

        Assert.Equal([ApiOwner.Unknown(), ApiOwner.Unknown(), ApiOwner.Unknown(), Checkout], (await ReadAsync()).Select(api => api.Owner));
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private RepositoryJournal Journal() => new(new FileRepositoryLines(folder), ConfiguredTeamBindings.Of(null, null), _ => { });

    private Task AttachAsync(RepositoryName repository) => Journal().RecordAsync(new RepositoryDecisionId(Guid.NewGuid()), held => held.Attach(
        new SpaceRepository(new TeamSpaceId("paiements"), repository), ConfirmedSpaces.None, new RepositoryTrace("Nadia", DateTimeOffset.UnixEpoch)), Token);

    private async Task<List<(string Api, ApiOwner Owner, RepositoryName? Repository)>> ReadAsync() =>
        [.. (await new CatalogueOwnedNow(new FileCatalogueStore(folder), new TeamSpaceRepositoryOwners(Journal()), assigned).ReadAsync(Token))!.Entries
            .Select(entry => (entry.Api.Identity.Name.Value, entry.Import.Owner, entry.Import.Repository))
            .OrderBy(api => api.Item1, StringComparer.Ordinal)];

    /// <summary>The last pass, made while checkout alone owned something: two APIs with their importers, one written before they were kept, one without contract.</summary>
    private Task PassAsync() => new FileCatalogueStore(folder).WriteAsync(InternalCatalogue.Of(
    [
        Imported("acme-payments", new ImportRepositories(null, new ImportingRepositories([Payments, Shared], []))),
        Imported("lost-orders", new ImportRepositories(null, new ImportingRepositories([], [Lost]))),
        Imported("kept-before", new ImportRepositories(null, null)),
        CatalogueEntry.WithoutContract(Served("traffic-only"), Checkout, new ContractProposal(
            new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([]))),
    ], DateTimeOffset.UnixEpoch), Token);

    private static CatalogueEntry Imported(string api, ImportRepositories repositories) =>
        new(Served(api), new ApiImport(Checkout, new ImportOrigin(new ImportDate(null), repositories)));

    private static ServedApi Served(string api) => new(ApiIdentity.Of(api, "1.0"), ApiProtocol.Rest);
}
