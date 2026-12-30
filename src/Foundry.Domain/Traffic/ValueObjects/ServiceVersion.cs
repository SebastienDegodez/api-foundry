namespace Foundry.Domain.Traffic;

/// <summary>
/// The version of the service whose traffic a Collector exports, the <c>service.version</c> of its resource (E2.4), as
/// observed. Untrusted text (§11 Données): a version blank or longer than <see cref="Longest"/> characters reads as
/// absent, never cut.
/// </summary>
public sealed record ServiceVersion
{
    internal const int Longest = 255;

    private ServiceVersion(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The version of that text, none when it is blank or too long.</summary>
    public static ServiceVersion? Read(string text) =>
        text.Trim() is { Length: > 0 and <= Longest } version ? new ServiceVersion(version) : null;
}
