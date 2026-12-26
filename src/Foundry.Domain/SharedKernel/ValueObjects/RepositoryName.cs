namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A git repository on its forge: on GitHub, exactly <c>owner/name</c> (<c>payments/order-api</c>). Shared kernel.
/// Refused with <see cref="RepositoryLocationInvalidException"/> unless it is exactly as many segments of git names
/// (<see cref="GitNames"/>) as its forge names repositories by. Kept as its forge compares names
/// (<see cref="Forge.Normalized"/>): on GitHub, in lower case.
/// </summary>
public sealed record RepositoryName
{
    public RepositoryName(Forge forge, string value)
    {
        GitNames.Exactly(value, forge.Segments);
        Forge = forge;
        Value = forge.Normalized(value);
    }

    public Forge Forge { get; }

    public string Value { get; }

    /// <summary>
    /// The name as the forges compare it, regardless of case: <c>Contoso/payments/ACME-sdk</c> is <c>contoso/Payments/acme-sdk</c>
    /// on Azure DevOps too, which keeps the case a person reads.
    /// </summary>
    public string Compared => Value.ToLowerInvariant();

    /// <summary>
    /// The repository this text names, its forge told by how it names them: <c>owner/name</c> is on GitHub,
    /// <c>organization/project/repository</c> on Azure DevOps. Any other text is refused.
    /// </summary>
    public static RepositoryName Written(string? text) =>
        new((text ?? string.Empty).Split('/').Length == Forge.AzureDevOps.Segments ? Forge.AzureDevOps : Forge.GitHub, text ?? string.Empty);

    /// <summary>Whether this name is that of the same repository.</summary>
    public bool IsThatOf(RepositoryName other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Forge == other.Forge && Compared == other.Compared;
    }
}
