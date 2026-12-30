using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Draws;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The right « API: Modify » on a single API (A2.2), for every way of proposing examples: the API is the one the contract
/// describes, whatever brought it, and a reader who was not given it is refused before the settings of the team are read.
/// </summary>
public sealed class ExamplesOfOneApiTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("Acme Payments", "1.0");
    private static readonly ContractDocument Contract = new("acme-payments.yaml", "openapi: 3.0.3");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, "acme/payments", "main", "openapi.yaml");

    public static TheoryData<string> Ways => [.. Generations.Keys];

    private static readonly Dictionary<string, Func<Sources, IUserAuthorization, Task>> Generations = new()
    {
        ["uploaded contract"] = (sources, user) => new ProposeContractExamplesUseCase(sources, new NoGapAnswers(), user)
            .HandleAsync(new GenerateExamplesQuery("p-1", Payments, Contract, []), Token).AsTask(),
        ["contract of a repository"] = (sources, user) => new ProposeRepositoryContractExamplesUseCase(sources, new NoGapAnswers(), user)
            .HandleAsync(new ProposeRepositoryContractExamplesQuery("p-1", Payments, Location, []), Token).AsTask(),
        ["imported API"] = (sources, user) => new ProposeImportedApiExamplesUseCase(sources, new NoGapAnswers(), new NoHiddenApis(), user)
            .HandleAsync(new ProposeImportedApiExamplesQuery("p-1", Payments, AcmePayments, []), Token).AsTask(),
        ["scenarios"] = (sources, user) => new ProposeScenarioExamplesUseCase(sources, user)
            .HandleAsync(new GenerateExamplesFromScenariosQuery("p-1", Payments, Contract, []), Token).AsTask(),
        ["gaps asked of the AI"] = (sources, user) => new FillExampleGapsUseCase(sources, null!, null!, new NoHiddenApis(), user)
            .HandleAsync(new FillExampleGapsCommand(new ProposalId("p-1"), Payments, new ExampleGapSource.Upload(Contract), [], default), Token).AsTask(),
        ["Arazzo document"] = (sources, user) => new GenerateArazzoExamplesUseCase(sources, null!, new SeededDrawSource(), user)
            .GenerateAsync(new GenerateArazzoExamplesQuery(new ProposalId("p-1"), Payments, Contract, new ArazzoDocument("flow.arazzo.yaml", "arazzo: 1.0.0")), Token).AsTask(),
    };

    [Theory]
    [MemberData(nameof(Ways))]
    public async Task A_reader_proposes_examples_of_the_one_API_they_were_given(string way)
    {
        var (given, other) = (new Sources(), new Sources());

        await Record.ExceptionAsync(() => Generations[way](given, ReaderGiven("Acme Payments")));
        await Assert.ThrowsAsync<ReaderMayNotChangeException>(() => Generations[way](other, ReaderGiven("Acme Refunds")));

        Assert.Equal((true, false), (given.SettingsRead, other.SettingsRead));
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public async Task Someone_outside_the_team_is_refused_before_any_contract_is_read(string way)
    {
        var sources = new Sources();

        await Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => Generations[way](sources, SignedInUser.MemberOf("checkout-team")));

        Assert.False(sources.ContractRead);
    }

    [Fact]
    public async Task The_examples_of_the_traffic_are_refused_to_a_reader_of_the_API_before_the_traffic_is_read() =>
        await Assert.ThrowsAsync<ReaderMayNotChangeException>(() => new ProposeTrafficExamplesUseCase(null!, null!, null!, new SeededDrawSource(), ReaderGiven("Acme Refunds"))
            .HandleAsync(new ProposeTrafficExamplesQuery("p-1", Payments, AcmePayments), Token).AsTask());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SignedInUser ReaderGiven(string api) => SignedInUser.ReaderGiven(new ApiName(api), Payments.Value);

    /// <summary>A contract of Acme Payments, wherever it is read, and the settings of the team, whose reading ends the generation.</summary>
    private sealed class Sources : IScenarioExampleSources, IArazzoExampleSources, IDesignRepositoryReads, IRepositoryOwners, IRepositoryContractsGateway, IMicrocksContractsGateway
    {
        public bool ContractRead { get; private set; }

        public bool SettingsRead { get; private set; }

        public ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
        {
            SettingsRead = true;
            throw new InvalidOperationException("the generation goes on");
        }

        public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken)
        {
            ContractRead = true;
            return ValueTask.FromResult(new RestContract(AcmePayments, null!));
        }

        public ValueTask<RestContract> ContractAsync(ContractDocument contract, CancellationToken cancellationToken) => ReadAsync(contract, cancellationToken);

        public ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken) => ValueTask.CompletedTask;

        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) => Kept();

        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Kept();

        public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new AllowedRepositories([Location.Branch.Repository]));

        public ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => new(new BoundRepositories([new RepositoryScope(Forge.GitHub, "acme/*")]));

        public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => ValueTask.FromResult(ApiOwner.Common());

        public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyDictionary<RepositoryName, ApiOwner>>(repositories.ToDictionary(repository => repository, _ => ApiOwner.Common()));

        public IOwnedApis Owned() => new AdmittingOwnedApis();

        public IRepositoryOwners Owners() => this;

        public IDesignRepositoryReads TeamReads() => this;

        public IRepositoryContractsGateway Repositories() => this;

        public IMicrocksContractsGateway Microcks() => this;

        public IDrawSource Draws() => throw NotRead();

        public AlgorithmCatalog Catalog() => throw NotRead();

        public IApiExamplesWriterGateway Writer() => throw NotRead();

        public IApiMetadataWriterGateway MetadataWriter() => throw NotRead();

        public ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw NotRead();

        public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => throw NotRead();

        public ValueTask<WrittenWorkflows> ArazzoAsync(ArazzoDocument document, CancellationToken cancellationToken) => throw NotRead();

        public ValueTask<WorkflowContract> WorkflowContractAsync(ContractDocument contract, CancellationToken cancellationToken) => throw NotRead();

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) => throw NotRead();

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) => throw NotRead();

        private ValueTask<ContractDocument?> Kept()
        {
            ContractRead = true;
            return ValueTask.FromResult<ContractDocument?>(Contract);
        }

        private static InvalidOperationException NotRead() => new("not read on this path");
    }
}
