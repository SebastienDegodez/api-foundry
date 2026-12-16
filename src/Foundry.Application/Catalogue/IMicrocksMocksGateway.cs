using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="TryExampleOnMockUseCase"/> (FR-105, EP-001-S08): sends the request of an example to the mock of an
/// API in Microcks, at the address of the call the domain decided (<see cref="MockCall"/>, under the address of the mock)
/// and nowhere else, and brings back the answer of the mock as it is. Throws <see cref="MockUnreachableException"/> when
/// the mock does not answer.
/// </summary>
public interface IMicrocksMocksGateway
{
    /// <summary>The answer of the mock to this request of an example, sent to <see cref="MockCall.Address"/> of <paramref name="call"/>.</summary>
    Task<MockAnswer> SendAsync(MockCall call, ImportedExampleRequest request, CancellationToken cancellationToken);
}

/// <summary>The answer of a mock, as it is: its status, its media type and its body as text.</summary>
public sealed record MockAnswer(int Status, string MediaType, string Body);
