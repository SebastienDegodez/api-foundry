using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the mocks Microcks serves (EP-001-S08): the mock at an address answers a request with the answer a
/// scenario gives it for that request (its verb, path, query and body), as Microcks answers with the response of the
/// example the request matches; a request it holds no answer for gets <c>404</c> and no body, as Microcks finds no
/// response for it. Once stopped, no mock answers: every call is refused as a mock out of reach. It keeps every call it
/// received, with the address it was sent to. The real Microcks runs in a container in the integration tests; the suite of
/// the scenarios runs no container (AGENTS.md).
/// </summary>
internal sealed class MocksOfMicrocks : IMicrocksMocksGateway
{
    private readonly List<(string Mock, ImportedExampleRequest Request, MockAnswer Answer)> answers = [];
    private readonly List<(Uri Mock, ImportedExampleRequest Request)> calls = [];
    private bool stopped;

    /// <summary>Every call the mocks received, with the address it was sent to, in order.</summary>
    public IReadOnlyList<(Uri Mock, ImportedExampleRequest Request)> Calls => calls;

    /// <summary>The mock at <paramref name="mock"/> answers <paramref name="answer"/> to this request.</summary>
    public void Answer(string mock, ImportedExampleRequest request, MockAnswer answer) => answers.Add((mock, request, answer));

    /// <summary>The mocks no longer answer: every call fails as a mock out of reach.</summary>
    public void Stop() => stopped = true;

    public ValueTask<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        calls.Add((mock, request));
        if (stopped)
        {
            throw new MockUnreachableException();
        }
        var answered = answers.FirstOrDefault(known => known.Mock == AddressOf(mock) && Same(known.Request, request));
        return ValueTask.FromResult(answered.Answer ?? new MockAnswer(404, null, string.Empty));
    }

    /// <summary>An address as the scenarios write it, without a trailing slash.</summary>
    public static string AddressOf(Uri mock) => mock.AbsoluteUri.TrimEnd('/');

    private static bool Same(ImportedExampleRequest known, ImportedExampleRequest sent) =>
        (known.Method, known.Path, known.Query, known.Body) == (sent.Method, sent.Path, sent.Query, sent.Body);
}
