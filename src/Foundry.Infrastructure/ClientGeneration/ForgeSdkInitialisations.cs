using Foundry.Application.ClientGeneration;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>Adapter of <see cref="ISdkInitialisationsGateway"/> (EP-007).</summary>
internal sealed class ForgeSdkInitialisations(IReadOnlyDictionary<Forge, ISdkRepositoryForge> forges, ITeamSpaceSettings settings) : ISdkInitialisationsGateway
{
    public const string ManifestPath = ".foundry/manifest.json";

    public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken) =>
        throw new NotImplementedException((forges, settings).ToString());

    public Task OpenAsync(SdkInitialisationId id, SdkInitialisation initialisation, TeamSpaceId owner, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
