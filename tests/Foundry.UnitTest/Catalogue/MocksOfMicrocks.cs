using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the mocks Microcks serves (EP-001-S08): it keeps every call it receives, at the address of the
/// mock it was sent to, and answers a request the answer a scenario gave it, as it is, keyed by the verb, the path and
/// the body of the request, as Microcks dispatches it; once stopped, it answers nothing, as a mock out of reach. The real
/// Microcks is called by the integration tests.
/// </summary>
internal sealed class MocksOfMicrocks : IMicrocksMocksGateway
{
    private readonly Dictionary<(string Method, string Path, string Body), MockAnswer> answers = [];
    private bool stopped;

    /// <summary>Every call the mocks received, in order.</summary>
    public List<(Uri Mock, ImportedExampleRequest Request)> Calls { get; } = [];

    /// <summary>Every answer the mocks gave, in order.</summary>
    public List<MockAnswer> Answered { get; } = [];

    /// <summary>The mock answers this request with this answer.</summary>
    public void Answer(ImportedExampleRequest request, MockAnswer answer) => answers[(request.Method, request.Path, request.Body)] = answer;

    /// <summary>The mock no longer answers.</summary>
    public void Stop() => stopped = true;

    public Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        Calls.Add((mock, request));
        if (stopped)
        {
            throw new MockUnreachableException();
        }

        var answer = answers[(request.Method, request.Path, request.Body)];
        Answered.Add(answer);
        return Task.FromResult(answer);
    }
}
