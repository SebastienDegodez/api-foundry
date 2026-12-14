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
}
