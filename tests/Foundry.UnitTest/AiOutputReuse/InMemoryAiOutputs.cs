using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiOutputReuse;

/// <summary>
/// The AI outputs of the acceptance tests, in memory (internal gateway, in-memory by policy), per team space, provider and
/// API. The file store is proven apart.
/// </summary>
internal sealed class InMemoryAiOutputs : IAiOutputsGateway
{
    private readonly Dictionary<string, WrittenAiOutputs> outputs = [];

    private WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) =>
        outputs.GetValueOrDefault(Key(teamSpaceId, provider, api)) ?? WrittenAiOutputs.None();

    private void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change) =>
        outputs[Key(teamSpaceId, provider, api)] = change(Written(teamSpaceId, provider, api));

    public ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Written(teamSpaceId, provider, api));

    public ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
    {
        Update(teamSpaceId, provider, api, change);
        return ValueTask.CompletedTask;
    }

    private static string Key(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) =>
        string.Join('\u0000', teamSpaceId.Value, provider.Identifier, api.Name.Value, api.Version.Value);
}
