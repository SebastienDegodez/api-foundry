using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Access;

/// <summary>
/// A personal token as its person holds it (A6.3): <c>foundry_pat_</c>, which the tools that look for secrets recognise, then 256
/// random bits written as 64 hexadecimal digits. It is shown once and never kept; written in a text by mistake, it only gives its prefix.
/// </summary>
public sealed class PersonalTokenText
{
    /// <summary>What every personal token starts with.</summary>
    public const string Prefix = "foundry_pat_";

    /// <summary>The random bytes of a token.</summary>
    public const int RandomBytes = 32;

    private const int Length = 12 + (2 * RandomBytes);
    private static readonly SearchValues<char> Digits = SearchValues.Create("0123456789abcdef");

    private readonly string value;

    private PersonalTokenText(string value)
    {
        this.value = value;
    }

    /// <summary>The token of these random bytes, drawn by the caller from a cryptographic generator.</summary>
    /// <exception cref="ArgumentException">There are not <see cref="RandomBytes"/> of them.</exception>
    public static PersonalTokenText Of(ReadOnlySpan<byte> random) => random.Length == RandomBytes
        ? new PersonalTokenText(Prefix + Convert.ToHexStringLower(random))
        : throw new ArgumentException("a personal token holds 32 random bytes", nameof(random));

    /// <summary>The token this text writes; none when it has not the shape of one.</summary>
    public static PersonalTokenText? Read(string? text) => IsToken(text) ? new PersonalTokenText(text!) : null;

    /// <summary>Whether this text claims to be a personal token, well written or not.</summary>
    public static bool IsClaimedBy(string text) => text.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>The token itself, for the one answer that shows it.</summary>
    public string Reveal() => value;

    public TokenFingerprint Fingerprint() => new(Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(value))));

    public override string ToString() => Prefix + "…";

    private static bool IsToken(string? text) =>
        text?.Length == Length && text.StartsWith(Prefix, StringComparison.Ordinal) && text.AsSpan(Prefix.Length).IndexOfAnyExcept(Digits) < 0;
}
