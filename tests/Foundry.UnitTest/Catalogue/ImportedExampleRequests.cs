using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the requests of the examples Microcks imported (EP-001-S08): none until a scenario imports the
/// request of an example, as Microcks imports it from the contract of the API. The real Microcks is read in a container by
/// the integration tests; the suite of the scenarios runs no container (AGENTS.md).
/// </summary>
internal sealed class ImportedExampleRequests : IExampleRequestsGateway
{
    private readonly Dictionary<ApiIdentity, List<ImportedExampleRequest>> imported = [];

    /// <summary>Microcks imported the request of this example of this API.</summary>
    public void Import(ApiIdentity api, ImportedExampleRequest request)
    {
        if (!imported.TryGetValue(api, out var requests))
        {
            imported[api] = requests = [];
        }
        requests.Add(request);
    }

    public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedExampleRequest>>(imported.TryGetValue(api, out var requests) ? [.. requests] : []);
}

/// <summary>Microcks imported the request of no example: the pages of the scenarios that never try an operation.</summary>
internal sealed class NoExampleRequests : IExampleRequestsGateway
{
    public static readonly NoExampleRequests Instance = new();

    public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);
}
