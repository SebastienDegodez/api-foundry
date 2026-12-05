using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The name a Collector gives the service whose traffic it exports, its <c>service.name</c> (E2.4): the name of a flow,
/// as observed. Untrusted text (§11 Données): a name blank or longer than <see cref="Longest"/> characters reads as
/// absent, never cut.
/// </summary>
public sealed record ServiceName
{
    /// <summary>The reason given when the name is blank or too long.</summary>
    public const string OutOfBounds = "service-name-holds-1-to-255-characters";

    internal const int Longest = 255;

    public ServiceName(string value)
    {
        var name = PlainText.Strip(value);
        Value = IsName(name) ? name : throw new ArgumentException(OutOfBounds, nameof(value));
    }

    public string Value { get; }

    /// <summary>The service name of that text, none when it is blank or too long.</summary>
    public static ServiceName? Read(string text) => IsName(PlainText.Strip(text)) ? new ServiceName(text) : null;

    private static bool IsName(string name) => name.Length is > 0 and <= Longest;
}
