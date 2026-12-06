using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiOutputReuse;

/// <summary>
/// The AI outputs of the acceptance tests, in memory (internal gateway, in-memory by policy), per team space, provider and
/// API. The file store is proven apart. Port of InMemoryAiOutputs.java.
/// </summary>
internal sealed class InMemoryAiOutputs : IAiOutputsGateway
{
    private readonly Dictionary<string, WrittenAiOutputs> outputs = [];

    public WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) =>
        outputs.GetValueOrDefault(Key(teamSpaceId, provider, api)) ?? WrittenAiOutputs.None();

    public void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change) =>
        outputs[Key(teamSpaceId, provider, api)] = change(Written(teamSpaceId, provider, api));

    private static string Key(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) =>
        string.Join('\u0000', teamSpaceId.Value, provider.Identifier, api.Name.Value, api.Version.Value);
}
