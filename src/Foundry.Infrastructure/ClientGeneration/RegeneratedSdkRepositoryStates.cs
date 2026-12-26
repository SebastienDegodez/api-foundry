using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The states of the SDK repositories with the regeneration a pull request proposes (EP-007), on the version the manifest of its
/// branch names, which only the « SDK » tab shows: whoever starts a regeneration does without this second read, whose failure
/// would stop it. When it fails the state is unknown, never « regeneration expected », which nothing then tells.
/// </summary>
internal sealed class RegeneratedSdkRepositoryStates(ISdkRepositoryStatesGateway states, IReadOnlyDictionary<Forge, ISdkRepositoryForge> forges) : ISdkRepositoryStatesGateway
{
    public async Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var state = await states.StateOfAsync(repository, cancellationToken).ConfigureAwait(false);
        if (state is not AutonomousRepository autonomous)
        {
            return state;
        }

        try
        {
            var reading = await forges[repository.Repository.Forge]
                .RegenerationAsync(repository.Repository, SdkManifestJson.Path, SdkRegenerationBranch.Of(repository.Target.Language), cancellationToken).ConfigureAwait(false);
            return SdkRepositoryState.Autonomous(autonomous.Contract, RegenerationOf(reading));
        }
        catch (SdkRepositoryForgeUnavailableException)
        {
            return SdkRepositoryState.Unknown;
        }
    }

    public Uri AddressOf(RepositoryName repository) => states.AddressOf(repository);

    /// <summary>The regeneration a pull request proposes; none when the manifest of its branch names no contract.</summary>
    private static SdkRegenerationOpen? RegenerationOf(SdkRegenerationReading? reading) =>
        reading is { Manifest: { } manifest, PullRequest: var open } && SdkManifestJson.ContractOf(manifest) is { } contract ? new SdkRegenerationOpen(contract, open) : null;
}
