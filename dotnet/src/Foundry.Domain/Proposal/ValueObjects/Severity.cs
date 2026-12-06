namespace Foundry.Domain.Proposal;

/// <summary>
/// How a change affects the consumers of the API (E1.20): from the submission, <c>compatible</c> when it names none,
/// until the compatibility classification of E1.14 exists.
/// </summary>
public enum Severity
{
    Breaking,
    Compatible,
}

/// <summary>The written form of a <see cref="Severity"/>.</summary>
public static class Severities
{
    /// <summary>The severity written this way (<c>breaking</c>); refused with <see cref="ArgumentException"/> otherwise.</summary>
    public static Severity Named(string text)
    {
        // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
        return Enum.GetValues<Severity>().Cast<Severity?>().FirstOrDefault(severity => severity!.Value.Text() == text)
            ?? throw new ArgumentException("Unknown severity: " + text);
    }

    /// <summary>The text of the severity: <c>breaking</c>.</summary>
    public static string Text(this Severity severity) => severity.ToString().ToLowerInvariant();
}
