using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the requests of the examples Microcks imported (EP-001-S08), as Test design publishes them: none until a
/// scenario imports one. The real reading of Microcks runs in a container in the integration tests; the suite of the scenarios
/// runs no container (AGENTS.md).
/// </summary>
internal sealed class ImportedExampleRequests : IExampleRequestsGateway
{
    private readonly Dictionary<ApiIdentity, List<ImportedExampleRequest>> imported = [];

    /// <summary>Microcks imports this request of an example of this API from now on.</summary>
    public void Import(ApiIdentity api, ImportedExampleRequest request)
    {
        if (!imported.TryGetValue(api, out var requests))
        {
            imported[api] = requests = [];
        }

        requests.Add(request);
    }

    /// <summary>The request of this example of this API, as Microcks imported it.</summary>
    public ImportedExampleRequest Of(ApiIdentity api, string example) => imported[api].Single(request => request.Example == example);

    public Task<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([.. imported.GetValueOrDefault(api) ?? []]);
}

/// <summary>Microcks imported no request of any example: the scenarios that never try an operation on its mock.</summary>
internal sealed class NoExampleRequests : IExampleRequestsGateway
{
    public static readonly NoExampleRequests Instance = new();

    public Task<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);
}
