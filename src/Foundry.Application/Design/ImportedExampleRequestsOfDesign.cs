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

    private static PublishedExampleRequest? Published(ImportedExampleMessage message)
    {
        var separator = message.Operation.IndexOf(' ', StringComparison.Ordinal);
        if (separator <= 0)
        {
            return null;
        }

        var resolved = ExampleRequestPath.Of(new RequestPathTemplate(message.Operation[(separator + 1)..]), message.Parameters);
        return new PublishedExampleRequest(
            message.Operation, message.Example, message.Operation[..separator], resolved.Path, resolved.Query, message.Headers, message.Body)
        {
            ResponseStatus = message.ResponseStatus,
            ResponseBody = message.ResponseBody,
        };
    }
}
