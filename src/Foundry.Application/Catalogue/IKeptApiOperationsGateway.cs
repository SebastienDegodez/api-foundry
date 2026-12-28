using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the operations of each API of the catalogue the last pass of the projection kept, the traffic counted of them
/// (FR-103), and the requests of their reviewed examples (EP-001-S08).
/// </summary>
public interface IKeptApiOperationsGateway
{
    /// <summary>The operations kept for this version of the API; none when none were kept for this version.</summary>
    Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The traffic counted of the operations kept for this version of the API; none when none were kept for this version,
    /// or when they were kept before the counts were (EP-001-S11).
    /// </summary>
    Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The requests of the reviewed examples kept beside the operations of this version of the API, which pre-fill the trial
    /// of the page of an operation (EP-001-S08); none when none were kept for this version, or when they were kept before the
    /// requests were.
    /// </summary>
    Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>
    /// The responses of the operations of this version of the API, read by the page of one operation and by the masks (FR-602); none
    /// when none were kept for this version, or when they were kept before the responses were.
    /// </summary>
    Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
