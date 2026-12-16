using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port of <see cref="ImportedExampleRequestsOfDesign"/> (FR-104, FR-105, EP-001-S08): the request of each example Microcks
/// imported for a version of an API, as Microcks holds it, read only.
/// </summary>
public interface IMicrocksExampleRequestsGateway
{
    /// <summary>
    /// The request of each example Microcks imported for this version of the API; none when Microcks holds no REST service
    /// of it; refused with <see cref="MicrocksUnavailableException"/> when Microcks does not answer.
    /// </summary>
    ValueTask<IReadOnlyList<MicrocksExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}

/// <summary>
/// The request of an example as Microcks holds it: its operation (<c>POST /payments/{paymentId}/capture</c>), the name of
/// the example, its parameters of path and of query in one list, as Microcks gives them, its headers and its body as text,
/// empty when none.
/// </summary>
public sealed record MicrocksExampleRequest(
    OperationKey Operation,
    string Example,
    IReadOnlyList<KeyValuePair<string, string>> Parameters,
    IReadOnlyDictionary<string, string> Headers,
    string Body);
