using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access.Published;

/// <summary>
/// What the trusted pipelines publish to the other contexts (EP-007): whether the pipeline of an SDK repository was revoked for its API, so that the context
/// that serves it its contract and starts it stops at the next call. Read again on every call; it fails while nobody can tell. Implemented by
/// <c>RevokedSdkPipelines</c>.
/// </summary>
public interface IRevokedSdkPipelines
{
    /// <summary>True once it is revoked and not authorised again since; false when the repository was given, at <paramref name="givenAt"/>, after the revocation. A gift whose date was not kept has none.</summary>
    Task<bool> IsRevokedAsync(ApiName api, RepositoryName repository, DateTimeOffset? givenAt, CancellationToken cancellationToken);
}
