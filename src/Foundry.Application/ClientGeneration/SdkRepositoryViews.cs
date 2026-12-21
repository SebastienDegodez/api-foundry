using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>The SDK repositories as their view models: each one given is still to initialise (EP-007).</summary>
internal static class SdkRepositoryViews
{
    public static IReadOnlyList<SdkRepositoryViewModel> Of(IEnumerable<SdkRepository> repositories) =>
        [.. repositories.Select(repository => new SdkRepositoryViewModel(repository.Target.Api.Value, repository.Target.Language.Value,
            repository.Repository.Forge.Identifier, repository.Repository.Value, SdkRepositoryViewModel.ToInitialize))];
}
