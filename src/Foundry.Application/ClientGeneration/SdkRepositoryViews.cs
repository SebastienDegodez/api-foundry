using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>The SDK repositories as their view models (EP-007).</summary>
internal static class SdkRepositoryViews
{
    /// <summary>Each one given, as the Administration lists it: to initialise.</summary>
    public static IReadOnlyList<SdkRepositoryViewModel> Of(IEnumerable<SdkRepository> repositories) =>
        [.. repositories.Select(repository => Given(repository, SdkRepositoryViewModel.ToInitialize))];

    /// <summary>
    /// One repository at this address in this state; its initialisation offered to a member of the owner team while it is to
    /// initialise.
    /// </summary>
    public static SdkRepositoryViewModel Of(SdkRepository repository, Uri address, SdkRepositoryState state, bool owned) => (state switch
    {
        InitialisationOpen open => Given(repository, SdkRepositoryViewModel.Initializing) with { PullRequest = open.PullRequest.AbsoluteUri },
        AutonomousRepository autonomous => Given(repository, SdkRepositoryViewModel.Autonomous) with { Contract = autonomous.Contract.Value },
        UnknownRepositoryState => Given(repository, SdkRepositoryViewModel.Unknown),
        _ => Given(repository, SdkRepositoryViewModel.ToInitialize) with { Initializable = owned },
    }) with
    { Address = address.AbsoluteUri };

    private static SdkRepositoryViewModel Given(SdkRepository repository, string state) =>
        new(repository.Target.Api.Value, repository.Target.Language.Value, repository.Repository.Forge.Identifier, repository.Repository.Value, state);
}
