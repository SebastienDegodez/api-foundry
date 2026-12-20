using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// In-memory double of the messages Microcks imported for each example of a version of an API (EP-001-S08, EP-001-S22):
/// none until a test imports one. The real reading of Microcks' REST API is tested by the integration tests.
/// </summary>
internal sealed class MicrocksExampleMessages : IMicrocksExampleRequestsGateway
{
    private readonly Dictionary<ApiIdentity, List<ImportedExampleMessage>> imported = [];

    /// <summary>Microcks imports this message of an example of this version of the API.</summary>
    public void Import(ApiIdentity api, ImportedExampleMessage message)
    {
        if (!imported.TryGetValue(api, out var messages))
        {
            imported[api] = messages = [];
        }

        messages.Add(message);
    }

    /// <summary>The message Microcks imported for this example.</summary>
    public ImportedExampleMessage Of(ApiIdentity api, string example) => imported[api].Single(message => message.Example == example);

    public ValueTask<IReadOnlyList<ImportedExampleMessage>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedExampleMessage>>([.. imported.GetValueOrDefault(api) ?? []]);
}
