using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The team token a Collector sends in the <c>x-foundry-token</c> header of its exports: it designates exactly one team
/// space (E2.7). At least 16 characters and no space, refused with <see cref="TrafficTokenInvalidException"/> otherwise.
/// It is never shown whole: only <see cref="Masked"/>.
/// </summary>
public sealed record TrafficToken
{
    private const int LeastLength = 16;
    private const int ShownEnd = 4;
    private const string Hidden = "••••••••";
    private const string Prefix = "fdy_";

    public TrafficToken(string? value)
    {
        Value = IsToken(value) ? value : throw new TrafficTokenInvalidException();
    }

    public string Value { get; }

    /// <summary>
    /// The token as a person may see it: Foundry's prefix <c>fdy_</c> when it has it, then hidden characters and its last
    /// four (<c>fdy_••••••••3f2a</c>); nothing else of it, whatever it holds (<c>••••••••3f2a</c>).
    /// </summary>
    public string Masked() =>
        (Value.StartsWith(Prefix, StringComparison.Ordinal) ? Prefix : string.Empty) + Hidden + Value[^ShownEnd..];

    public override string ToString() => Masked();

    private static bool IsToken([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? value) =>
        value is { Length: >= LeastLength } && !value.Any(character => PlainText.IsBlank(character.ToString()));
}
