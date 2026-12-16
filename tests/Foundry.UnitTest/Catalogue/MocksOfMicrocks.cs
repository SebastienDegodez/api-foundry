using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the mocks Microcks serves (EP-001-S08): the mock of an API lives at its address and answers a
/// request the answer a scenario gave it, as it is, keyed by the verb, the path and the body of the request, as Microcks
/// dispatches it; once stopped, it answers nothing, as a mock out of reach. A call to any other address, or a request
/// the mock was given no answer for, finds no mock and fails: the scenario sees it in the outcome of the trial, never by
/// reading the double. The real Microcks is called by the integration tests.
/// </summary>
internal sealed class MocksOfMicrocks : IMicrocksMocksGateway
{
    private readonly Dictionary<(string Mock, string Method, string Path, string Body), MockAnswer> answers = [];
    private readonly HashSet<string> stopped = [];

    /// <summary>The mock at <paramref name="mock"/> answers this request with this answer.</summary>
    public void Answer(Uri mock, ImportedExampleRequest request, MockAnswer answer) =>
        answers[(AddressOf(mock), request.Method, request.Path, request.Body)] = answer;

    /// <summary>The mock at <paramref name="mock"/> no longer answers.</summary>
    public void Stop(Uri mock) => stopped.Add(AddressOf(mock));

    public Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        var address = AddressOf(mock);
        if (stopped.Contains(address))
        {
            throw new MockUnreachableException();
        }

        return answers.TryGetValue((address, request.Method, request.Path, request.Body), out var answer)
            ? Task.FromResult(answer)
            : throw new InvalidOperationException($"no mock at {address} answers {request.Method} {request.Path} {request.Body}");
    }

    private static string AddressOf(Uri mock) => mock.AbsoluteUri.TrimEnd('/');
}
