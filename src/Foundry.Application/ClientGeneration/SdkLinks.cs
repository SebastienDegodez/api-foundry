using Foundry.Application.ClientGeneration.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The implementation of <see cref="ISdkLinks"/>: the repositories the administrators gave to Foundry, but those whose pipeline was
/// revoked. No entry point: the downstream adapters call it through the published query.
/// </summary>
public sealed class SdkLinks(ISdkRepositoriesGateway repositories, ISdkPipelineRevocations revocations) : ISdkLinks
{
    public async Task<bool?> HasSdkAsync(ApiName api, CancellationToken cancellationToken)
    {
        var given = await repositories.ReadAsync(cancellationToken);
        try
        {
            foreach (var repository in given.Of(api))
            {
                if (!await revocations.IsRevokedAsync(repository, cancellationToken))
                {
                    return true;
                }
            }
        }
        catch (SdkPipelineRevocationsUnreadableException)
        {
            return null;
        }

        return given.ReadWhole ? false : null;
    }
}
