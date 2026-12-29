using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The guides of an API with the folder they are in: a guide of that folder may tell of any API whose contract is beside it, so it is read only
/// by whoever sees them all.
/// </summary>
public sealed record FolderGuides(ApiGuides Guides, GuidesFolder Folder)
{
    public static readonly FolderGuides None = new(ApiGuides.None, GuidesFolder.None);

    /// <summary>What a person who sees this catalogue reads of them: nothing while a private API of the folder is hidden from that person, as if there were no guide.</summary>
    public ApiGuides ReadIn(InternalCatalogue seen, PrivateApis privates) =>
        Folder.SharedWith.Any(api => privates.Hold(api) && !seen.Entries.Holds(api)) ? ApiGuides.None : Guides;

    /// <summary>Whether a private API of the folder keeps them from the other teams.</summary>
    public bool AreSharedWithAny(PrivateApis privates) => Folder.SharedWith.Any(privates.Hold);
}

/// <summary>
/// The folder of the guides of an API: the last ones known, its own first, as Microcks forgets them while an import fails, and the names of the
/// other APIs that have its own.
/// </summary>
public sealed record GuidesFolder(ValueList<KnownFolder> Known, ValueList<ApiName> SharedWith)
{
    public static readonly GuidesFolder None = new([], []);
}
