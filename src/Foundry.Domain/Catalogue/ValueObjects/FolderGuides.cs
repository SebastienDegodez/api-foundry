using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The guides of an API with the names of the other APIs whose contract is beside the same folder: a guide of that folder may tell of any of
/// them, so it is read only by whoever sees them all.
/// </summary>
public sealed record FolderGuides(ApiGuides Guides, ValueList<ApiName> SharedWith)
{
    public static readonly FolderGuides None = new(ApiGuides.None, []);

    /// <summary>What a person who sees this catalogue reads of them: nothing while a private API of the folder is hidden from that person, as if there were no guide.</summary>
    public ApiGuides ReadIn(InternalCatalogue seen, PrivateApis privates) =>
        SharedWith.Any(api => privates.Hold(api) && !seen.Entries.Holds(api)) ? ApiGuides.None : Guides;

    /// <summary>Whether a private API of the folder keeps them from the other teams.</summary>
    public bool AreSharedWithAny(PrivateApis privates) => SharedWith.Any(privates.Hold);
}
