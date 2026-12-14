using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the AI outputs a team space has written, per provider and API (E1.7, 2nd sentence; §11 Isolation): what its AI
/// answered about each operation, so that a later generation takes it again instead of asking the AI again.
/// </summary>
public interface IAiOutputsGateway
{
    /// <summary>The outputs written for this API by this provider; none when none is.</summary>
    ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps the outputs this change makes of the current ones of this API and provider, read again at once so that two
    /// generations never lose each other's outputs.
    /// </summary>
    ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken);

    /// <summary>Outputs never kept: every generation asks the AI, as an instance without store.</summary>
    static IAiOutputsGateway None() => new NoOutputs();

    private sealed class NoOutputs : IAiOutputsGateway
    {
        public ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(WrittenAiOutputs.None());

        public ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;
    }
}
