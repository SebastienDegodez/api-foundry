namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language of the client a lock of Kiota fixes, as Kiota writes it (<c>CSharp</c>, <c>Python</c>, <c>Java</c>), whoever ran Kiota: also
/// one Foundry does not generate (<see cref="ClientLanguage"/>). Compared without regard to case.
/// </summary>
public sealed record LockedLanguage(string Value)
{
    public static LockedLanguage DotNet { get; } = new("CSharp");

    /// <summary>This language as a lock names it.</summary>
    public static LockedLanguage Of(ClientLanguage language) => language == ClientLanguage.CSharp ? DotNet : new(language.Value);

    public bool IsDotNet() => Is(ClientLanguage.CSharp);

    public bool Is(ClientLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return string.Equals(Value, language.Value, StringComparison.OrdinalIgnoreCase);
    }
}
