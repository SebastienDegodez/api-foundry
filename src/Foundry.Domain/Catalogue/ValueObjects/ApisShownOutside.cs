using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs that a partner company, or anyone who did not sign in, may be shown now (A4.2, NFR-P07): those a team answers for, and those
/// whose owner alone is unknown, their importer having failed. It names what is shown, never what is hidden: whatever it does not name
/// answers as an API that does not exist. Being opened, or public, is decided apart.
/// </summary>
public sealed record ApisShownOutside
{
    private readonly ValueList<ApiName> names;

    private ApisShownOutside(IEnumerable<ApiName> names)
    {
        this.names = new ValueList<ApiName>(names);
    }

    /// <summary>Nothing: before the first pass, and while nobody can tell which API lost its owner.</summary>
    public static ApisShownOutside None { get; } = new([]);

    /// <summary>The APIs of this catalogue, each owned as it is now, but those no team owns; nothing before the first pass.</summary>
    public static ApisShownOutside Of(InternalCatalogue? catalogue) =>
        catalogue is null ? None : new(catalogue.Entries.Except(catalogue.Entries.Unowned()).Select(entry => entry.Name()));

    /// <summary>Whether the API of this name may be shown.</summary>
    public bool Hold(ApiName api) => names.Contains(api);
}
