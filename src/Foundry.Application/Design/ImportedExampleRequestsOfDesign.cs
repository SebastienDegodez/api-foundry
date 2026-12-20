using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignImportedExampleRequests"/> (EP-001-S08): the request of each example Microcks
/// imported for a version of an API, its verb and its path template read from the operation Microcks names
/// (<c>POST /payments/{paymentId}/capture</c>), its path and its query string resolved from the parameters of the example
/// (<see cref="ExampleRequestPath"/>). An operation Microcks names without a verb and a path gives no request. No entry
/// point: the catalogue's adapter calls it through the interface.
/// </summary>
public sealed class ImportedExampleRequestsOfDesign(IMicrocksExampleRequestsGateway microcks) : IDesignImportedExampleRequests
{
    public async ValueTask<IReadOnlyList<PublishedExampleRequest>> RequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        [.. (await microcks.RequestsOfAsync(api, cancellationToken)).Select(Published).OfType<PublishedExampleRequest>()];

    /// <summary>The request of the example, none when its operation is not a verb and a path template.</summary>
    private static PublishedExampleRequest? Published(ImportedExampleMessage message) =>
        message.Operation.Split(' ', 2) is [var method, var template] ? Request(message, method, new RequestPathTemplate(template)) : null;

    private static PublishedExampleRequest Request(ImportedExampleMessage message, string method, RequestPathTemplate template)
    {
        var resolved = ExampleRequestPath.Of(template, message.Parameters);
        return new PublishedExampleRequest(message.Operation, message.Example, method, resolved.Path, resolved.Query, message.Headers, message.Body)
        {
            ResponseStatus = message.ResponseStatus,
            ResponseBody = message.ResponseBody,
        };
    }
}
