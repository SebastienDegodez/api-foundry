using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The guides of an API as JSON: <c>owner</c>, the team that wrote them; <c>guides</c>, in the order that team chose, each with the name of
/// its file, its title and <c>changedAt</c>, its last change (<c>null</c> when the forge told none); <c>leftOut</c>, for that team alone, the files
/// too long, how many are too many, and both limits (<c>null</c> otherwise); <c>sharedWithPrivate</c>, for that team alone, whether a private API of
/// the same folder keeps them from the other teams.
/// </summary>
internal sealed record ApiGuidesView(CatalogueOwnerView Owner, IReadOnlyList<GuideOutlineViewModel> Guides, GuidesLeftOutViewModel? LeftOut, bool SharedWithPrivate)
{
    public static ApiGuidesView Of(ApiGuidesViewModel guides) => new(CatalogueOwnerView.Of(guides.Owner), guides.Guides, guides.LeftOut, guides.SharedWithPrivate);
}

/// <summary>One guide as JSON: the team that wrote it, and <c>text</c>, its Markdown as written, that whoever shows it must not trust.</summary>
internal sealed record ApiGuideView(CatalogueOwnerView Owner, string Name, string Title, DateTimeOffset? ChangedAt, string Text)
{
    public static ApiGuideView Of(ApiGuideViewModel guide) =>
        new(CatalogueOwnerView.Of(guide.Owner), guide.Guide.Name, guide.Guide.Title, guide.Guide.ChangedAt, guide.Text);
}
