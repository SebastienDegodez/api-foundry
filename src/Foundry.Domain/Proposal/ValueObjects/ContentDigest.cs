using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The SHA-256 of a text, in lowercase hexadecimal: what the previews show and the downloads and pull requests compare (E1.10,
/// E3.3).
/// </summary>
public sealed record ContentDigest(string Value)
{
    public static ContentDigest Of(string text) =>
        new(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
}
