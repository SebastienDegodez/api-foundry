using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the mocks Microcks serves (EP-001-S08): each mock, by its address, answers a request of the verb, path,
/// query and body a scenario gives with the answer the scenario gives, and records every request it received. A request it
/// holds no answer for gets the status 400 and no body, an answer no scenario expects. A stopped mock answers
/// nothing: every request fails as a mock out of reach. The real mocks of Microcks run in a container in the integration
/// tests; the suite of the scenarios runs no container (AGENTS.md).
/// </summary>
internal sealed class MocksOfMicrocks : IMicrocksMocksGateway
{
    private readonly Dictionary<(Uri Mock, string Method, string Path, string Query, string? Body), MockAnswer> answers = [];
    private readonly List<(Uri Mock, ImportedExampleRequest Request)> received = [];
    private bool stopped;

    /// <summary>The requests the mocks received, in their order, each with the address of the mock it was sent to.</summary>
    public IReadOnlyList<(Uri Mock, ImportedExampleRequest Request)> Received => received;

    /// <summary>The mock at <paramref name="mock"/> answers this request with this answer from now on.</summary>
    public void Answer(Uri mock, ImportedExampleRequest request, MockAnswer answer) =>
        answers[(mock, request.Method, request.Path, request.Query, request.Body)] = answer;

    /// <summary>The mocks no longer answer: every request fails as a mock out of reach.</summary>
    public void Stop() => stopped = true;

    public Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        received.Add((mock, request));
        return stopped
            ? Task.FromException<MockAnswer>(new MockUnreachableException())
            : Task.FromResult(answers.GetValueOrDefault((mock, request.Method, request.Path, request.Query, request.Body)) ?? new MockAnswer(400, null, string.Empty));
    }
}
