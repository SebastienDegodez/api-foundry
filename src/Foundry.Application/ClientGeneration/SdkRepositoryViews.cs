using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>The SDK repositories as their view models (EP-007).</summary>
internal static class SdkRepositoryViews
{
    /// <summary>Each one given, as the Administration lists it: to initialise.</summary>
    public static IReadOnlyList<SdkRepositoryViewModel> Of(IEnumerable<SdkRepository> repositories) =>
        [.. repositories.Select(repository => Given(repository, SdkRepositoryViewModel.ToInitialize))];

    /// <summary>One repository in this state, its code told against the version of the contract in force, if any.</summary>
    public static SdkRepositoryViewModel Of(SdkRepository repository, SdkRepositoryState state, ApiVersion? inForce) => state switch
    {
        InitialisationOpen open => Given(repository, SdkRepositoryViewModel.Initializing) with { PullRequest = open.PullRequest.AbsoluteUri },
        AutonomousRepository autonomous => Of(repository, inForce is null ? null : autonomous.FreshnessAgainst(inForce)) with { Contract = autonomous.Contract.Value },
        UnknownRepositoryState => Given(repository, SdkRepositoryViewModel.Unknown),
        _ => Given(repository, SdkRepositoryViewModel.ToInitialize),
    };

    private static SdkRepositoryViewModel Of(SdkRepository repository, SdkFreshness? freshness) => freshness switch
    {
        SdkUpToDate => Given(repository, SdkRepositoryViewModel.UpToDate),
        SdkRegenerationInReview { Regeneration: var open } => Given(repository, SdkRepositoryViewModel.RegenerationInReview) with
        {
            Regeneration = open.Contract.Value,
            PullRequest = open.PullRequest.AbsoluteUri,
        },
        SdkRegenerationExpected expected => Given(repository, SdkRepositoryViewModel.RegenerationExpected) with { Regeneration = expected.InForce.Value },
        _ => Given(repository, SdkRepositoryViewModel.Autonomous),
    };

    private static SdkRepositoryViewModel Given(SdkRepository repository, string state) =>
        new(repository.Target.Api.Value, repository.Target.Language.Value, repository.Repository.Forge.Identifier, repository.Repository.Value, state);
}
