using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the mocks Microcks serves (EP-001-S08): the mock of an API lives at its address and answers a
/// request the answer a scenario gave it, as it is, keyed by the address the request is sent to (the path and the query
/// of the request under the address of the mock), its verb and its body, as Microcks dispatches it; once stopped, a mock
/// answers nothing, as a mock out of reach. A call to any other address, or a request the mock was given no answer for,
/// finds no mock and fails: the scenario sees it in the outcome of the trial, never by reading the double. The real
/// Microcks is called by the integration tests.
/// </summary>
internal sealed class MocksOfMicrocks : IMicrocksMocksGateway
{
    private readonly Dictionary<(string Address, string Method, string Body), MockAnswer> answers = [];
    private readonly List<string> stopped = [];

    /// <summary>The mock at <paramref name="mock"/> answers this request with this answer.</summary>
    public void Answer(Uri mock, ImportedExampleRequest request, MockAnswer answer) =>
        answers[(AddressUnder(mock, request), request.Method, request.Body)] = answer;

    /// <summary>The mock at <paramref name="mock"/> no longer answers.</summary>
    public void Stop(Uri mock) => stopped.Add(RootOf(mock) + "/");

    public Task<MockAnswer> SendAsync(MockCall call, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        var address = call.Address.AbsoluteUri;
        if (stopped.Any(mock => address.StartsWith(mock, StringComparison.Ordinal)))
        {
            throw new MockUnreachableException();
        }

        return answers.TryGetValue((address, request.Method, request.Body), out var answer)
            ? Task.FromResult(answer)
            : throw new InvalidOperationException($"no mock answers {request.Method} {address} {request.Body}");
    }

    /// <summary>The address of this request under the mock at <paramref name="mock"/>: its path, then its query string when it has one.</summary>
    private static string AddressUnder(Uri mock, ImportedExampleRequest request) =>
        new Uri(RootOf(mock) + request.Path + (request.Query.Length == 0 ? string.Empty : "?" + request.Query), UriKind.Absolute).AbsoluteUri;

    private static string RootOf(Uri mock) => mock.AbsoluteUri.TrimEnd('/');
}
