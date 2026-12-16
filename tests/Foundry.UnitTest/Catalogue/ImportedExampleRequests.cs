using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the requests of the examples Microcks imported, by version of API (EP-001-S08): none until a
/// scenario imports one. The real reading of Microcks' messages is tested by the integration tests.
/// </summary>
internal sealed class ImportedExampleRequests : IExampleRequestsGateway
{
    private readonly Dictionary<ApiIdentity, List<ImportedExampleRequest>> imported = [];

    /// <summary>Microcks imports the request of this example of this version of the API.</summary>
    public void Import(ApiIdentity api, ImportedExampleRequest request)
    {
        if (!imported.TryGetValue(api, out var requests))
        {
            imported[api] = requests = [];
        }

        requests.Add(request);
    }

    /// <summary>The request Microcks imported for this example.</summary>
    public ImportedExampleRequest Of(ApiIdentity api, string example) => imported[api].Single(request => request.Example == example);

    public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedExampleRequest>>([.. imported.GetValueOrDefault(api) ?? []]);
}

/// <summary>Microcks imported no request of any example: the pages of these scenarios offer no example for a trial.</summary>
internal sealed class NoExampleRequests : IExampleRequestsGateway
{
    public static readonly NoExampleRequests Instance = new();

    public ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);
}
