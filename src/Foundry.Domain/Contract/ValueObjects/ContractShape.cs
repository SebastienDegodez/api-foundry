namespace Foundry.Domain.Contract;

/// <summary>
/// What <c>diff.classifier v1</c> compares of a contract (E1.14): the version it gives itself and the facts its
/// consumers rely on. Built only by the <c>IContractShapes</c> gateway, so no parser type reaches the classifier.
/// </summary>
public sealed record ContractShape(ContractVersion Version, ShapeFacts Facts)
{
    /// <summary>Its version, then its facts in a canonical order, one a line (FR-301): what its print hashes.</summary>
    public string CanonicalText() => Version.Text + '\n' + Facts.Canonical();
}
