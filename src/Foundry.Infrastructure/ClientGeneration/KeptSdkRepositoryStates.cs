using System.Collections.Concurrent;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The states of the SDK repositories as the « SDK » tab reads them (EP-007): each one the forge told is kept in memory for
/// <see cref="Kept"/>, so that the forge is not called at each display. A state unknown is not one the forge told: it is asked
/// again at the next display. What acts on a repository asks its forge, never this one.
/// </summary>
internal sealed class KeptSdkRepositoryStates(ISdkRepositoryStatesGateway forge, TimeProvider clock) : ISdkRepositoryStatesGateway
{
    internal static readonly TimeSpan Kept = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<SdkRepository, (SdkRepositoryState State, DateTimeOffset Until)> states = new();

    public async Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken)
    {
        if (states.TryGetValue(repository, out var kept) && clock.GetUtcNow() < kept.Until)
        {
            return kept.State;
        }

        var state = await forge.StateOfAsync(repository, cancellationToken).ConfigureAwait(false);
        if (state != SdkRepositoryState.Unknown)
        {
            states[repository] = (state, clock.GetUtcNow() + Kept);
        }

        return state;
    }

    public Uri AddressOf(RepositoryName repository) => forge.AddressOf(repository);

    /// <summary>Asks the forge again at the next display.</summary>
    public void Forget(SdkRepository repository) => states.TryRemove(repository, out _);
}
