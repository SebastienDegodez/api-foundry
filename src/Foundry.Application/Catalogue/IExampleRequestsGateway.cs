using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectApiOperationsUseCase"/> (FR-104, FR-105, EP-001-S08): the request of each example Microcks
/// imported for a version of an API, by operation and by name, so that the pass keeps beside the operations the request of
/// each reviewed example, which pre-fills the trial of the page. Owned by the catalogue: the adapter asks Test design's
/// published query; no page reads Microcks.
/// </summary>
public interface IExampleRequestsGateway
{
    /// <summary>The requests of the examples Microcks imported for this version of the API; none when it holds none.</summary>
    ValueTask<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
