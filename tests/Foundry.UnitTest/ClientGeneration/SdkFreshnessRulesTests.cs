using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// What sdk-freshness.feature does not show of the state of an SDK repository kept for its tab (EP-007): a pull request whose
/// manifest names no contract proposes no regeneration; whoever initialises a repository reads its forge, and the tab then
/// reads it again, even when the pull request could not be opened.
/// </summary>
public sealed class SdkFreshnessRulesTests
{
    private static readonly SdkRepository Dotnet = new(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp),
        new RepositoryName(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("not a manifest")]
    [InlineData("""{"api": "acme-payments"}""")]
    public async Task A_pull_request_whose_manifest_names_no_contract_proposes_no_regeneration(string? manifest)
    {
        var forge = new OneReading(new SdkRepositoryReading("""{"contract": "2.4.0"}""", null, new SdkRegenerationReading(new Uri("https://github.com/pull/7"), manifest)));
        var initialisations = new ForgeSdkInitialisations(new Dictionary<Forge, ISdkRepositoryForge> { [Forge.GitHub] = forge }, null!, new Uri("https://github.com/"));

        Assert.Equal(SdkRepositoryState.Autonomous(new ApiVersion("2.4.0")), await initialisations.StateOfAsync(Dotnet, Token));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_tab_reads_the_forge_again_once_the_initialisation_is_opened_or_refused(bool refused)
    {
        var forge = new Initialised(refused);
        var tab = new KeptSdkRepositoryStates(forge, new FakeTimeProvider());
        var told = new ToldSdkInitialisations(forge, tab);
        await tab.StateOfAsync(Dotnet, Token);

        await told.StateOfAsync(Dotnet, Token);
        Assert.Equal(2, forge.Reads);
        await tab.StateOfAsync(Dotnet, Token);
        Assert.Equal(3, forge.Reads);
        var failure = await Record.ExceptionAsync(() => told.OpenAsync(new SdkInitialisationId(Guid.NewGuid()), new SdkInitialisation(Dotnet, null!), new TeamSpaceId("payments-team"), Token));

        Assert.Equal(refused, failure is SdkRepositoryForgeUnavailableException);
        Assert.Equal(new InitialisationOpen(Initialised.PullRequest), await tab.StateOfAsync(Dotnet, Token));
    }

    [Fact]
    public void The_branch_of_the_regeneration_is_the_one_its_workflow_opens_the_pull_request_from()
    {
        var contract = new SdkContract(ApiIdentity.Of("acme-payments", "2.4.0"), "openapi: 3.0.3\n");
        var files = new KiotaSdkProjects((_, _, _) => Task.CompletedTask, new PinnedKiota()).CreatedOnce(SdkProject.Of(contract.Api.Name), contract, Forge.GitHub);

        Assert.Contains("BRANCH: " + SdkRegenerationBranch.Of(ClientLanguage.CSharp).Value + "\n",
            Assert.Single(files.All, file => file.Path == ".github/workflows/regenerate.yml").Content, StringComparison.Ordinal);
    }

    private sealed class OneReading(SdkRepositoryReading reading) : ISdkRepositoryForge
    {
        public Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, SdkBranches branches, CancellationToken cancellationToken) =>
            Task.FromResult<SdkRepositoryReading?>(reading);

        public Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>A repository to initialise, then initialising once asked, whether the forge answered or not.</summary>
    private sealed class Initialised(bool refused) : ISdkInitialisationsGateway
    {
        public static readonly Uri PullRequest = new("https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1");

        private SdkRepositoryState state = SdkRepositoryState.ToInitialize;

        public int Reads { get; private set; }

        public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult(state);
        }

        public Uri AddressOf(RepositoryName repository) => throw new NotSupportedException();

        public Task OpenAsync(SdkInitialisationId id, SdkInitialisation initialisation, TeamSpaceId owner, CancellationToken cancellationToken)
        {
            state = SdkRepositoryState.Initializing(PullRequest);
            return refused ? throw new SdkRepositoryForgeUnavailableException(Forge.GitHub) : Task.CompletedTask;
        }
    }
}
