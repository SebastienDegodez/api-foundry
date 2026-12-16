namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="TryExampleOnMockUseCase"/> (FR-105, EP-001-S08): sends the request of an example to the mock of its
/// API in Microcks, and brings back its answer as it is; a mock that does not answer is refused with
/// <see cref="MockUnreachableException"/>, never answered in its place.
/// </summary>
public interface IMicrocksMocksGateway
{
    /// <summary>The answer of the mock at <paramref name="mock"/>, the address of the mock of the API, to this request.</summary>
    ValueTask<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken);
}

/// <summary>An answer of a mock: its status, its media type (none when it gives none) and its body as text.</summary>
public sealed record MockAnswer(int Status, string? MediaType, string Body);
