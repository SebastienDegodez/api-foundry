namespace Foundry.Domain.Catalogue;

/// <summary>
/// The access secret of a person to the recette of an API (NFR-04): sent to the declared address and told nowhere else, its
/// own text (<see cref="ToString"/>) included. A text a header carries, of <see cref="Shortest"/> characters at least: a
/// shorter one could not be kept out of an answer without hiding answers that never held it.
/// </summary>
public sealed class RecetteSecret
{
    /// <summary>The fewest characters of a secret.</summary>
    public const int Shortest = 8;

    /// <summary>The length of the shortest part of a secret that is not told.</summary>
    private const int Told = 4;

    /// <summary>What stands for a text that repeats a part of the secret: under <see cref="Told"/> characters, it holds no part of any secret.</summary>
    public const string Mark = "***";

    private readonly string value;
    private readonly HashSet<string> parts;

    private RecetteSecret(string value)
    {
        this.value = value;
        parts = [.. PartsOf(value)];
    }

    /// <summary>The secret this text is; refused with <see cref="RecetteSecretRefusedException"/>, which never repeats it.</summary>
    public static RecetteSecret Of(string? written)
    {
        if (string.IsNullOrEmpty(written))
        {
            throw new RecetteSecretRefusedException(RecetteSecretFlaw.Missing);
        }

        if (!written.All(character => character is > ' ' and <= '~'))
        {
            throw new RecetteSecretRefusedException(RecetteSecretFlaw.NotSendable);
        }

        return written.Length < Shortest ? throw new RecetteSecretRefusedException(RecetteSecretFlaw.TooShort) : new(written);
    }

    /// <summary>Whether this text holds 4 characters in a row of the secret.</summary>
    public bool IsRepeatedIn(string text) => PartsOf(text).Any(parts.Contains);

    /// <summary>
    /// Whether this text, all that is written of an answer, repeats 4 characters in a row of the secret more often than
    /// <paramref name="own"/>, the same text without what the answer brought: the words of the command line are not taken from
    /// the secret, even when they look like it.
    /// </summary>
    public bool IsRepeatedIn(string text, string own)
    {
        var expected = CountsOf(own);
        return CountsOf(text).Any(count => count.Value > expected.GetValueOrDefault(count.Key));
    }

    /// <summary>The value of the header that carries the secret, after this scheme when it has one.</summary>
    internal string After(string scheme) => scheme + value;

    /// <summary>Never the secret.</summary>
    public override string ToString() => Mark;

    private Dictionary<string, int> CountsOf(string text) => PartsOf(text).Where(parts.Contains).CountBy(part => part).ToDictionary();

    /// <summary>Every run of <see cref="Told"/> characters of this text.</summary>
    private static IEnumerable<string> PartsOf(string text) => Enumerable.Range(0, Math.Max(0, text.Length - Told + 1)).Select(start => text.Substring(start, Told));
}
