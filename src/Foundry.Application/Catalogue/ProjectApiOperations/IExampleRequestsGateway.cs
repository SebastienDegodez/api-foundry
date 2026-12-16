using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectApiOperationsUseCase"/> (FR-104, FR-105, EP-001-S08): the request of each example Microcks
/// imported for this version of the API, by operation and by name of example, as Test design publishes it; the pass keeps
/// those of the examples a person reviewed, which pre-fill the trial of an operation on its mock. No page reads Microcks.
/// </summary>
public interface IExampleRequestsGateway
{
    /// <summary>The requests of the examples Microcks imported for this version of the API; none when it holds none.</summary>
    Task<IReadOnlyList<ImportedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
