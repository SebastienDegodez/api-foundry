using Foundry.Application.Design;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// What the AI settings need checked at the start without blocking it (E4.5): the key file of an OpenAI-compatible
/// endpoint must hold a key. The host awaits <see cref="RunAsync"/> before it serves; a setting that cannot be used
/// stops the start, naming it.
/// </summary>
internal sealed class AiStartCheck(IAiEngineGateway engines)
{
    /// <summary>Checks the engines of the instance; throws <see cref="ArgumentException"/> naming the setting that cannot be used.</summary>
    /// <param name="cancellationToken">Ends the check, which is then cancelled.</param>
    public Task RunAsync(CancellationToken cancellationToken) =>
        engines is InstanceAiEngines instance ? instance.CheckStartAsync(cancellationToken) : Task.CompletedTask;
}
