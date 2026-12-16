namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="TryExampleOnMockUseCase"/> (FR-105, EP-001-S08): sends the request of an example to the mock of an API in
/// Microcks, at <c>mock</c>, the address of the mock of the API as the server reaches it, and nowhere else, and gives back
/// what the mock answered, as it is. Throws <see cref="MockUnreachableException"/> when the mock does not answer.
/// </summary>
public interface IMicrocksMocksGateway
{
    /// <summary>What the mock at <paramref name="mock"/> answers to this request.</summary>
    Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken);
}
