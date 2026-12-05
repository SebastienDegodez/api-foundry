namespace Foundry.Domain.Contract;

/// <summary>
/// What <c>diff.classifier v1</c> says of a proposed contract (E1.14): its classified changes, and the version of the
/// contract it replaces, from which the next one is suggested.
/// </summary>
public sealed record CompatibilityReport(ClassifiedChanges Changes, ContractVersion Current)
{
    public Compatibility Compatibility => Changes.Compatibility;

    /// <summary>The version the proposed contract calls for: the next major one when a change breaks a consumer; none when the current version is not numbered.</summary>
    public ContractVersion? Suggested => Current.Next(Compatibility.Bump);
}
