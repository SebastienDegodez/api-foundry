using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// Where an SDK repository stands and where it lives, as <see cref="ForgeSdkInitialisations"/> tells it (EP-007): unknown when
/// its forge is not served or Foundry's application cannot read it, so that the « SDK » tab is still read; its page on GitHub,
/// or on Azure DevOps, whatever its forge answers.
/// </summary>
public sealed class ForgeSdkInitialisationsTests
{
    private static readonly SdkRepository Dotnet = new(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp),
        new RepositoryName(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet"));

    [Fact]
    public async Task A_repository_on_a_forge_not_served_or_that_the_application_cannot_read_stands_unknown()
    {
        var token = TestContext.Current.CancellationToken;

        Assert.Equal(SdkRepositoryState.Unknown, await Initialisations([]).StateOfAsync(Dotnet, token));
        Assert.Equal(SdkRepositoryState.Unknown, await Initialisations(new() { [Forge.GitHub] = new Unreadable() }).StateOfAsync(Dotnet, token));
    }

    [Fact]
    public void A_repository_is_addressed_on_the_web_of_its_forge()
    {
        var initialisations = Initialisations([]);

        Assert.Equal(new Uri("https://ghe.acme.internal/payments-team/acme-payments-sdk-dotnet"), initialisations.AddressOf(Dotnet.Repository));
        Assert.Equal(new Uri("https://dev.azure.com/acme/payments/_git/acme-payments-sdk-dotnet"),
            initialisations.AddressOf(new RepositoryName(Forge.AzureDevOps, "acme/payments/acme-payments-sdk-dotnet")));
    }

    private static ForgeSdkInitialisations Initialisations(Dictionary<Forge, ISdkRepositoryForge> forges) =>
        new(forges, new NoSettings(), new Uri("https://ghe.acme.internal/"));

    /// <summary>A forge where Foundry's application is not installed on the repository.</summary>
    private sealed class Unreadable : ISdkRepositoryForge
    {
        public Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) =>
            Task.FromResult<SdkRepositoryReading?>(null);

        public Task<SdkRegenerationReading?> RegenerationAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class NoSettings : ITeamSpaceSettings
    {
        public ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
