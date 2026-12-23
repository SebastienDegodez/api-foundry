namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language of the client a lock of Kiota fixes, as Kiota writes it (<c>CSharp</c>, <c>Python</c>), whoever ran Kiota: also
/// one Foundry does not generate (<see cref="ClientLanguage"/>). Compared without regard to case.
/// </summary>
public sealed record LockedLanguage(string Value)
{
    public static LockedLanguage DotNet { get; } = new("CSharp");

    public bool IsDotNet() => string.Equals(Value, DotNet.Value, StringComparison.OrdinalIgnoreCase);
}
