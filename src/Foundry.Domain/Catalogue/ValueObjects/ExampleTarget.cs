using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the request of an example targets under the mock of its API (FR-104, FR-105, EP-001-S08): its verb and where it goes.
/// </summary>
public sealed record ExampleTarget(string Method, RequestAddress Address)
{
    private const char Space = ' ';
    private const char Pair = '&';

    /// <summary>
    /// The target of an example of this operation (<c>POST /payments/{paymentId}/capture</c>) from the parameters Microcks
    /// imported with it: each parameter the path of the operation names written in its place, the others in the query
    /// string, in their order.
    /// </summary>
    public static ExampleTarget Resolved(OperationKey operation, IEnumerable<RequestParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var key = operation.Value.Split(Space, 2);
        var template = key[^1];
        var given = parameters.ToList();
        var path = given.Where(parameter => parameter.IsIn(template)).Aggregate(template, (written, parameter) => parameter.WrittenInto(written));
        var query = string.Join(Pair, given.Where(parameter => !parameter.IsIn(template)).Select(parameter => parameter.AsQueryPair()));
        return new(key[0], new RequestAddress(path, query));
    }
}
