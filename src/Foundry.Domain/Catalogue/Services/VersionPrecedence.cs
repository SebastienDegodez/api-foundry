using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Which of two imports of one API the catalogue lists, its most recent version (FR-101, FR-102), as <see cref="ImportedVersion"/> ranks them.</summary>
public static class VersionPrecedence
{
    /// <summary>The entry ranked first: <paramref name="one"/> when nothing tells them apart.</summary>
    public static CatalogueEntry First(CatalogueEntry one, CatalogueEntry other) =>
        ImportedVersion.Precedence.Compare(one.ImportedVersion(), other.ImportedVersion()) >= 0 ? one : other;
}
