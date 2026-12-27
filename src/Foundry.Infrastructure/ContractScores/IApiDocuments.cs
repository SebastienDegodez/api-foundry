using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>One JSON document per API, where the instance keeps its state: in files (<see cref="ApiDocumentFiles"/>) or in a database (<see cref="ApiDocumentRows"/>), the very same.</summary>
internal interface IApiDocuments
{
    /// <summary>Keeps this document in place of the one of the same API.</summary>
    Task WriteAsync(ApiName api, string document, CancellationToken cancellationToken);

    /// <summary>The document of this API; none while none was written.</summary>
    Task<string?> OfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The documents of these APIs, in no order; one that does not open is told to <paramref name="unopened"/>, with why, and hides no other.</summary>
    Task<IReadOnlyList<string>> AmongAsync(IReadOnlyCollection<ApiName> apis, Action<string> unopened, CancellationToken cancellationToken);
}
