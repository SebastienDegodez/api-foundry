using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration.Published;

/// <summary>
/// What the SDK repositories publish to the other contexts (EP-007): those the administrators gave whose CI reads the contract of its API, with who gave each
/// and when, so that another context tells whose pipelines Foundry trusts. Implemented by <c>GivenSdkRepositories</c>.
/// </summary>
public interface IGivenSdkRepositories
{
    Task<IReadOnlyList<GivenSdkRepository>> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>An SDK repository: the API it holds the SDK of, its name on its forge, and who gave it and when, none when it was not kept.</summary>
public sealed record GivenSdkRepository(ApiName Api, RepositoryName Repository, string? Person, DateTimeOffset? At);
