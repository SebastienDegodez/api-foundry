using Foundry.Application.Design.Published;
using Foundry.Application.ImportedApis;
using Foundry.Application.Shared.Design;

namespace Foundry.Infrastructure.ImportedApis;

/// <summary>
/// Adapter of <see cref="IImportedApiOwnerships"/>: asks Test design's published <see cref="IDesignOwnedApis"/> and translates
/// its plain records into the listing's own. Microcks not answering is the listing's own
/// <see cref="ImportedApisUnavailableException"/>. Owns no rule.
/// </summary>
internal sealed class DesignImportedApiOwnerships(IDesignOwnedApis owned) : IImportedApiOwnerships
{
    public async ValueTask<IReadOnlyList<ImportedApiOwnership>> ImportedAsync(CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await owned.ImportedAsync(cancellationToken)).Select(api => new ImportedApiOwnership(api.Api, api.Owner, api.Labels))];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new ImportedApisUnavailableException(unavailable);
        }
    }
}
