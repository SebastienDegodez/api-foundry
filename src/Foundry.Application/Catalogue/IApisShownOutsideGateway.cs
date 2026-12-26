using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the APIs a partner company, or anyone who did not sign in, may be shown at this very moment (A4.2, NFR-P07). Asked at each of
/// their calls, so that an API that lost its owner is closed to them from the next one on, without waiting for a pass.
/// </summary>
public interface IApisShownOutsideGateway
{
    /// <summary>Those a team answers for now; none before the first pass, nor while the journal of the repositories or of the assignments cannot be read.</summary>
    Task<ApisShownOutside> ShownOutsideAsync(CancellationToken cancellationToken);
}
