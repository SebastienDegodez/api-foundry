using System.Security.Cryptography;
using System.Text;

namespace Foundry.Application.Proposal;

/// <summary>
/// The corrections of a contract (E1.15). Only what the contract links of Test design need is ported here: the digest a
/// preview shows and the download must still hold; the rest of the Java class belongs to the contract correction story.
/// </summary>
public static class ContractCorrections
{
    /// <summary>Java's <c>getBytes(UTF_8)</c> writes <c>?</c> for an unpaired surrogate.</summary>
    private static readonly Encoding JavaUtf8 = Encoding.GetEncoding("utf-8", new EncoderReplacementFallback("?"), DecoderFallback.ReplacementFallback);

    /// <summary>The SHA-256 of a corrected text, in hexadecimal: what a preview shows and the pull request must still hold.</summary>
    public static string Digest(string revised) => Convert.ToHexStringLower(SHA256.HashData(JavaUtf8.GetBytes(revised)));
}
