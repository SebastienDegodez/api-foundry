namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="TryExampleOnMockUseCase"/> (FR-105, EP-001-S08): sends the request of an example to the mock of an
/// API in Microcks, at the address of its mock and nowhere else, and brings back the answer of the mock as it is. Throws
/// <see cref="MockUnreachableException"/> when the mock does not answer.
/// </summary>
public interface IMicrocksMocksGateway
{
    /// <summary>The answer of the mock at <paramref name="mock"/> to this request of an example.</summary>
    Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken);
}

/// <summary>The answer of a mock, as it is: its status, its media type and its body as text.</summary>
public sealed record MockAnswer(int Status, string MediaType, string Body);
