using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An API of the catalogue: its name and version as Microcks names them, and how it is served (FR-101).</summary>
public sealed record ServedApi(ApiIdentity Identity, ApiProtocol Protocol)
{
    internal ApiName Name() => Identity.Name;

    internal ApiVersion Version() => Identity.Version;

    /// <summary>The order of the ordinal texts of the two versions: above zero when this one comes after.</summary>
    internal int OrdinalOrder(ServedApi other) => string.CompareOrdinal(VersionText(), other.VersionText());

    private string VersionText() => Identity.Version.Value;
}
