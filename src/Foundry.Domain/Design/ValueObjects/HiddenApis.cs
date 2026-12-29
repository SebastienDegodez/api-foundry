using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The names of the APIs a person must not know to exist, first-class collection: those private to teams of which they are none
/// (A5.3, NFR-A02).
/// </summary>
public sealed class HiddenApis(IReadOnlySet<ApiName> names)
{
    /// <summary>
    /// Refuses one of them as an API Microcks does not hold. Asked once Microcks told the owner, and before that owner refuses
    /// anything: any other order tells a hidden API from an absent one.
    /// </summary>
    public void RequireSeen(ApiIdentity api)
    {
        if (names.Contains(api.Name))
        {
            throw new ImportedApiNotFoundException(api);
        }
    }
}
