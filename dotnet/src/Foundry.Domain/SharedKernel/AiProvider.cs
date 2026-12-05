using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// An AI provider an instance enables and a team space chooses: <c>copilot-cli</c> (E4.5). Lower-case letters, digits
/// and <c>-</c>, starting with a letter or a digit, at most 40 characters.
/// </summary>
public sealed partial record AiProvider
{
    /// <summary>The reason given when a text is no provider name.</summary>
    public const string NotAnAiProvider = "not-an-ai-provider";

    private const string None = "none";

    public AiProvider(string identifier)
    {
        Identifier = IsProvider(identifier) ? identifier : throw new ArgumentException(NotAnAiProvider, nameof(identifier));
    }

    public string Identifier { get; }

    /// <summary>
    /// The provider this text names; none for <c>none</c>, a missing text or any text that is not a provider name:
    /// the team space then allows no AI.
    /// </summary>
    public static AiProvider? Named(string? text) =>
        IsProvider(text) && text != None ? new AiProvider(text!) : null;

    private static bool IsProvider(string? text) => text is not null && IdentifierPattern().IsMatch(text);

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,39}\z")]
    private static partial Regex IdentifierPattern();
}
