using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.ApiAssignments;

/// <summary>
/// The readers that find an API in the repository of a team, where the repository alone would tell its owner (A4.1): the audit of its
/// contracts, the audits kept, the pairs of its two sources, the contracts its traffic is read with, the catalogue and the pull requests
/// all follow the assignment.
/// checkout keeps api-facture and api-panier in its repository; api-facture is assigned to paiements.
/// </summary>
public sealed class AssignedApiReadersTest
{
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/checkout-api");

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contracts = new();
    private readonly Assigned assigned;
    private readonly TeamContractSourcesReader teamContracts;
    private readonly OwnedAuditSourceReader audits;

    public AssignedApiReadersTest()
    {
        assigned = new Assigned(sources);
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(assigned)), contracts);
        var declared = new TeamSpaceContracts(sources);
        teamContracts = new TeamContractSourcesReader(ownership, sources, new TeamDeclaredContractFiles(declared), sources, sources, sources);
        audits = new OwnedAuditSourceReader(sources, new OwnedApisOfDesign(ownership), new TeamDeclaredRepositories(declared), Primary());
        sources.SetUp(Checkout, new TeamSetup(new ContractSource(Repository, new ContractFilePattern("**/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(Checkout, new RepositoryScope(Forge.GitHub, Repository.Value));
        foreach (var api in new[] { "api-facture", "api-panier" })
        {
            sources.Commit(ContractLocation.Of(Forge.GitHub, Repository.Value, "main", api + ".yaml"), "git " + api, ContractFixtures.Empty(api, "1.0"));
            contracts.Prepare(api + ".yaml", ContractMother.RestContract(api + " 1.0", [new OperationKey("GET /items")]));
        }
    }

    [Fact]
    public async Task The_team_of_the_repository_audits_an_API_assigned_elsewhere_no_more()
    {
        assigned.Give("api-facture", "paiements");

        var audited = await AuditAsync();

        Assert.Equal(["git:api-panier.yaml"], audited.Contracts.Select(contract => contract.Key));
        Assert.Empty(audited.Unreadable);
    }

    [Fact]
    public async Task An_audit_kept_before_the_assignment_is_neither_listed_nor_found_after_it()
    {
        Assert.Equal(["git:api-facture.yaml", "git:api-panier.yaml"], (await AuditAsync()).Contracts.Select(contract => contract.Key).Order(StringComparer.Ordinal));

        assigned.Give("api-facture", "paiements");

        Assert.Equal(["git:api-panier.yaml"], (await new ListContractAuditsUseCase(audits, Contributor.OfTheTeam).ListAsync(Checkout, Token)).Contracts.Select(contract => contract.Key));
        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await new RetrieveContractAuditUseCase(audits, Contributor.OfTheTeam).RetrieveAsync(Checkout, "git:api-facture.yaml", Token));
    }

    [Fact]
    public async Task While_Microcks_does_not_answer_the_audits_kept_of_an_API_assigned_elsewhere_stay_hidden()
    {
        await AuditAsync();
        sources.StopMicrocks();
        assigned.Give("api-facture", "paiements");

        Assert.Equal(["git:api-panier.yaml"], (await new ListContractAuditsUseCase(audits, Contributor.OfTheTeam).ListAsync(Checkout, Token)).Contracts.Select(contract => contract.Key));
    }

    [Fact]
    public async Task The_sources_of_an_API_assigned_elsewhere_are_not_listed()
    {
        assigned.Give("api-facture", "paiements");

        Assert.Equal(["api-panier"], (await ListedAsync(Checkout)).Apis.Select(api => api.ApiName));
    }

    [Fact]
    public async Task An_API_assigned_is_neither_audited_nor_listed_from_a_repository_its_new_space_does_not_hold()
    {
        var paiements = new TeamSpaceId("paiements");
        sources.SetUp(paiements, new TeamSetup(new ContractSource(Repository, new ContractFilePattern("**/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(paiements, new RepositoryScope(Forge.GitHub, "acme/*"));
        assigned.Give("api-facture", "paiements");

        Assert.Empty((await ListedAsync(paiements)).Apis);
        Assert.Empty((await AuditAsync(paiements)).Contracts);
    }

    [Fact]
    public async Task The_traffic_is_read_with_the_owner_the_assignment_tells()
    {
        assigned.Give("api-facture", "paiements");

        var read = await TeamRestContracts.OfAsync(await teamContracts.OfAsync(Checkout, Token), contracts.ReadAsync, Token);

        Assert.Equal(
            [("api-facture", "paiements"), ("api-panier", "checkout")],
            read.Contracts.Select(contract => (contract.Contract.Api.Name.Value, Assert.Single(contract.Owner.Teams).Value)));
    }

    [Fact]
    public async Task The_catalogue_tells_the_space_of_each_API_assigned_whatever_its_repositories_and_leaves_one_without_contract_to_its_team()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-catalogue-assigned-");
        try
        {
            var store = new FileCatalogueStore(folder.FullName);
            await store.WriteAsync(InternalCatalogue.Of(
            [
                Imported("api-attached", new ImportRepositories(null, new ImportingRepositories([Repository], []))),
                Imported("api-lost", new ImportRepositories(null, new ImportingRepositories([], [Repository]))),
                Imported("api-kept-before", new ImportRepositories(null, null)),
                CatalogueEntry.WithoutContract(Served("api-traffic-only"), ApiOwner.Of([Checkout]), new ContractProposal(
                    new Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(DateTimeOffset.UnixEpoch, null)), new ProposedShape([]))),
            ], DateTimeOffset.UnixEpoch), Token);
            foreach (var api in new[] { "api-attached", "api-lost", "api-kept-before", "api-traffic-only" })
            {
                assigned.Give(api, "paiements");
            }

            var read = await new CatalogueOwnedNow(store, new TeamSpaceRepositoryOwners(assigned)).ReadAsync(Token);

            Assert.Equal(
                [("api-attached", "paiements"), ("api-kept-before", "paiements"), ("api-lost", "paiements"), ("api-traffic-only", "checkout")],
                read!.Entries.Select(entry => (entry.Api.Identity.Name.Value, Assert.Single(entry.Import.Owner.Teams).Value)).Order());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>The repository stays the team's, but the API of the proposal was assigned to another team since: nothing is approved and the forge is not asked.</summary>
    [Fact]
    public async Task A_pull_request_about_an_API_assigned_elsewhere_is_refused_before_its_proposal_is_approved()
    {
        InMemoryProposalRepository proposals = new();
        ProposalId id = new("api-facture-1.0");
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(id, Checkout, "api-facture", "1.0", id.Value,
            [new SubmittedFile("examples/api-facture-1.0.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(new OperationKey("GET /items"), "item 1", "nominal")]), Token);
        assigned.Give("api-facture", "paiements");
        var openPullRequest = TraceDoubles.OpenPullRequest(proposals, proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()), new UnaskedForge(),
            AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([Repository]))), new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(assigned)));

        var refusal = await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(() => openPullRequest.HandleAsync(
            new OpenPullRequestCommand(id, Checkout, RepositoryBranch.Of(Forge.GitHub, Repository.Value, "main"), new Reviewer("Lina")), Token));

        Assert.Equal([new TeamSpaceId("paiements")], refusal.Owner.Teams);
        Assert.False((await proposals.FindAsync(id, Checkout, Token))!.IsApproved());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CatalogueEntry Imported(string api, ImportRepositories repositories) =>
        new(Served(api), new ApiImport(ApiOwner.Of([Checkout]), new ImportOrigin(new ImportDate(null), repositories)));

    private static ServedApi Served(string api) => new(ApiIdentity.Of(api, "1.0"), ApiProtocol.Rest);

    private static TeamPrimarySources Primary() => new(new TeamSpacePrimarySources(new GitIsPrimary()));

    private Task<ContractSourceListViewModel> ListedAsync(TeamSpaceId space) =>
        new ListContractSourcesUseCase(new DesignTeamContracts(new TeamContractsOfDesign(teamContracts)), sources, Primary(), sources, Contributor.OfTheTeam).ListAsync(space, Token);

    private Task<AuditOverviewViewModel> AuditAsync() => AuditAsync(Checkout);

    private Task<AuditOverviewViewModel> AuditAsync(TeamSpaceId space) => new AuditContractsUseCase(
        new AuditContractSourceReader(audits, new DesignTeamContracts(new TeamContractsOfDesign(teamContracts)), sources, new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources))),
        new StoppedClock(), sources, sources, Contributor.OfTheTeam).AuditAsync(space, Token);

    private sealed class UnaskedForge : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) => throw new InvalidOperationException("the forge is asked");

        public ValueTask<OpenedPullRequest> OpenAsync(Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) => throw new InvalidOperationException("the forge is asked");
    }

    private sealed class GitIsPrimary : ITeamContractSourcesGateway
    {
        public ValueTask<PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => new(PrimarySource.Git);
    }
}
