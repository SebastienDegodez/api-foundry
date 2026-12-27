using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// What a partner, or anyone who did not sign in, may be shown (A2.9, NFR-P07): what <paramref name="shown"/> tells, but the APIs deleted
/// now; nothing while the journal of the deletions cannot be read, since nobody could tell them which API is deleted.
/// </summary>
internal sealed class ShownOutsideWithoutDeleted(IApisShownOutsideGateway shown, IDeletedApis deletions) : IApisShownOutsideGateway
{
    public async Task<ApisShownOutside> ShownOutsideAsync(CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await deletions.DeletedAsync(cancellationToken);
            return (await shown.ShownOutsideAsync(cancellationToken)).But(deleted);
        }
        catch (DeletedApisUnreadableException)
        {
            return ApisShownOutside.None;
        }
    }
}
