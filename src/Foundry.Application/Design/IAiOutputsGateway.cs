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
    WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api);

    /// <summary>
    /// Keeps the outputs this change makes of the current ones of this API and provider, read again at once so that two
    /// generations never lose each other's outputs.
    /// </summary>
    void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change);

    /// <summary>The async twin of <see cref="Written"/>: the same outputs, read without blocking.</summary>
    ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Update"/>: the same change, kept without blocking.</summary>
    ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken);

    /// <summary>Outputs never kept: every generation asks the AI, as an instance without store.</summary>
    static IAiOutputsGateway None() => new NoOutputs();

    private sealed class NoOutputs : IAiOutputsGateway
    {
        public WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) => WrittenAiOutputs.None();

        public void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change)
        {
            // Nothing is kept.
        }

        public ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(WrittenAiOutputs.None());

        public ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;
    }
}
