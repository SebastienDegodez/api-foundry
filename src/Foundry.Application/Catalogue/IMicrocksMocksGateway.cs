using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="TryExampleOnMockUseCase"/> and <see cref="CallOperationUseCase"/> (FR-105, FR-502): sends a request to
/// the mock of an API in Microcks, at the address of the call the domain decided (<see cref="MockCall"/>, under the address of the mock)
/// and nowhere else, and brings back the answer of the mock as it is. Throws <see cref="MockUnreachableException"/> when
/// the mock does not answer.
/// </summary>
public interface IMicrocksMocksGateway
{
    /// <summary>The answer of the mock to this request, sent to <see cref="MockCall.Address"/> of <paramref name="call"/>.</summary>
    Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken);
}

/// <summary>What is sent to a mock, or to a recette (<see cref="IRecettesGateway"/>), beside its address: the verb, the headers and the body as text (empty when none).</summary>
public sealed record MockRequest(string Method, IReadOnlyDictionary<string, string> Headers, string Body);

/// <summary>The answer of a mock, or of a recette, as it is: its status, its media type and its body as text.</summary>
public sealed record MockAnswer(int Status, string MediaType, string Body);
