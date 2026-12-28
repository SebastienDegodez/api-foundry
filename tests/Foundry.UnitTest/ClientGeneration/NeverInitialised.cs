using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>SDK repositories none initialised, of APIs no team of the caller owns: the « SDK » tab as before EP-007's initialisation.</summary>
internal sealed class NeverInitialised : ISdkRepositoryStatesGateway, ISdkInitialisationOffer
{
    public static NeverInitialised Repositories { get; } = new();

    public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken) => Task.FromResult(SdkRepositoryState.ToInitialize);

    public OfferedLanguages Offered() => OfferedLanguages.All;

    /// <summary>The page of a repository on its forge, as these repositories give it.</summary>
    public static string Address(string repository) => "https://forge.example/" + repository;

    public Uri AddressOf(RepositoryName repository) => new(Address(repository.Value));

    public Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => Task.FromResult<TeamSpaceId?>(null);
}
