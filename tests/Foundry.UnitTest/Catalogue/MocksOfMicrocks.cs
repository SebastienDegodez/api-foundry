using Foundry.Application.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// In-memory double of the mocks Microcks serves (EP-001-S08): each mock, by its address, answers a request of the verb, path,
/// query and body a scenario gives with the answer the scenario gives. A request it holds no answer for gets the status 400
/// and no body, an answer no scenario expects. A stopped mock answers nothing: every request sent to its address fails as a
/// mock out of reach, the other mocks still answer. The real mocks of Microcks run in a container in the integration tests;
/// the suite of the scenarios runs no container (AGENTS.md).
/// </summary>
internal sealed class MocksOfMicrocks : IMicrocksMocksGateway
{
    private readonly Dictionary<(Uri Mock, string Method, string Path, string Query, string? Body), MockAnswer> answers = [];
    private readonly HashSet<Uri> stopped = [];

    /// <summary>The mock at <paramref name="mock"/> answers this request with this answer from now on.</summary>
    public void Answer(Uri mock, ImportedExampleRequest request, MockAnswer answer) =>
        answers[(mock, request.Method, request.Path, request.Query, request.Body)] = answer;

    /// <summary>The mock at <paramref name="mock"/> no longer answers: every request sent to it fails as a mock out of reach.</summary>
    public void Stop(Uri mock) => stopped.Add(mock);

    public Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken) =>
        stopped.Contains(mock)
            ? Task.FromException<MockAnswer>(new MockUnreachableException())
            : Task.FromResult(answers.GetValueOrDefault((mock, request.Method, request.Path, request.Query, request.Body)) ?? new MockAnswer(400, null, string.Empty));
}
