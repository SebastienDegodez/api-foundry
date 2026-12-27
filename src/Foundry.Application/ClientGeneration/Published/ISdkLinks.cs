using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration.Published;

/// <summary>
/// Published query of the SDK repositories (EP-007): whether an API has one, whatever its forge and its language, so that another context
/// counts it. It checks no right. Implemented by <c>SdkLinks</c>.
/// </summary>
public interface ISdkLinks
{
    /// <summary>
    /// Whether this API has an SDK repository whose pipeline Foundry serves: one revoked no longer follows the contract. Read at each
    /// call; none while nobody can tell.
    /// </summary>
    Task<bool?> HasSdkAsync(ApiName api, CancellationToken cancellationToken);
}
