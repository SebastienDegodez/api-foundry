using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// The async twins of the Contract governance ports answer what their synchronous members answer: the contracts a team space
/// may audit, one contract of its repository, the text of an imported contract and the owned sources of the audits.
/// </summary>
public sealed class GovernanceAsyncTwinsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName PaymentRepository = new(Forge.GitHub, "payments/payment-api");
    private static readonly ApiIdentity PaymentApi = ApiIdentity.Of("Payment API", "2.1");
    private const string Artifact = "payment-api.yaml";

    private readonly InMemorySources sources = new();
    private readonly CancellationToken token = TestContext.Current.CancellationToken;

    public GovernanceAsyncTwinsTests()
    {
        sources.SetUp(Payments, new TeamSetup(new ContractSource(PaymentRepository, new ContractFilePattern("**/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(Payments, new RepositoryScope(Forge.GitHub, "payments/*"));
        var outline = ContractFixtures.Empty("Payment API", "2.1");
        sources.ImportApi(PaymentApi, "Payment API-2.1.yaml", "payment-microcks", outline);
        sources.ImportFrom(PaymentApi, PaymentRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, PaymentRepository.Value, "main", Artifact), "payment-git", outline);
    }

    [Fact]
    public async Task The_contracts_of_a_team_space_and_one_of_its_repository_are_read_without_blocking_as_they_are_read_with_it()
    {
        var teamContracts = TeamContracts();

        Assert.Equal(teamContracts.Of(Payments), await teamContracts.OfAsync(Payments, token), new AuditableContractsComparer());
        var one = await teamContracts.AtAsync(Payments, Artifact, token);
        Assert.Equal(teamContracts.At(Payments, Artifact), one);
        Assert.Equal("payment-git", one!.Content);
        Assert.Null(await teamContracts.AtAsync(Payments, "other.json", token));
    }

    [Fact]
    public async Task The_text_of_an_imported_contract_is_read_without_blocking_and_none_is_none()
    {
        var texts = new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources));

        Assert.Equal(texts.TextOf(PaymentApi), await texts.TextOfAsync(PaymentApi, token));
        Assert.Equal("payment-microcks", (await texts.TextOfAsync(PaymentApi, token))!.Content);
        Assert.Null(await texts.TextOfAsync(ApiIdentity.Of("Gone API", "1.0"), token));
    }

    [Fact]
    public async Task The_owned_sources_of_the_audits_answer_without_blocking_as_they_answer_with_it()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var owned = new OwnedAuditSourceReader(sources, ownership, new TeamDeclaredRepositories(new TeamSpaceContracts(sources)),
            new TeamPrimarySources(new TeamSpacePrimarySources(new Designated())));
        await sources.ReplaceAsync(Payments, SourceKind.Git, PaymentRepository, [], token);

        Assert.Equal(owned.Kept(Payments).Audits, (await owned.KeptAsync(Payments, token)).Audits);
        Assert.Equal(PaymentRepository, (await owned.KeptAsync(Payments, token)).ReadFrom);
        Assert.Equal(owned.ImportedApis().Select(api => api.Api), (await owned.ImportedApisAsync(token)).Select(api => api.Api));
        Assert.Equal(owned.OwnerOfRepository(PaymentRepository), await owned.OwnerOfRepositoryAsync(PaymentRepository, token));
    }

    private DesignTeamContracts TeamContracts()
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        return new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)), sources, sources, sources)));
    }

    private sealed class AuditableContractsComparer : IEqualityComparer<AuditableContracts>
    {
        public bool Equals(AuditableContracts? left, AuditableContracts? right) =>
            left is not null && right is not null
            && left.Contracts.SequenceEqual(right.Contracts) && left.Unreached.SequenceEqual(right.Unreached) && left.Repository == right.Repository;

        public int GetHashCode(AuditableContracts contracts) => contracts.Contracts.Count;
    }

    private sealed class Designated : Foundry.Application.Shared.TeamContext.ITeamContractSourcesGateway
    {
        public ValueTask<PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }
}
