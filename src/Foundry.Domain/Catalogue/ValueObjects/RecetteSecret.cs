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

    private readonly string value;

    private RecetteSecret(string value)
    {
        this.value = value;
    }

    /// <summary>The secret this text is; refused with <see cref="RecetteSecretRefusedException"/>, which never repeats it.</summary>
    public static RecetteSecret Of(string written)
    {
        ArgumentNullException.ThrowIfNull(written);
        if (!written.All(character => character is > ' ' and <= '~'))
        {
            throw new RecetteSecretRefusedException(RecetteSecretFlaw.NotSendable);
        }

        return written.Length < Shortest ? throw new RecetteSecretRefusedException(RecetteSecretFlaw.TooShort) : new(written);
    }

    /// <summary>Whether this text holds 4 characters in a row of the secret.</summary>
    public bool IsRepeatedIn(string text) =>
        Enumerable.Range(0, value.Length - Told + 1).Any(start => text.Contains(value.Substring(start, Told), StringComparison.Ordinal));

    /// <summary>The value of the header that carries the secret, after this scheme when it has one.</summary>
    internal string After(string scheme) => scheme + value;

    /// <summary>Never the secret.</summary>
    public override string ToString() => "***";
}
