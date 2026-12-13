using System.Security.Cryptography;
using System.Text;

namespace Foundry.Application.Proposal;

/// <summary>
/// The SHA-256 of a text, as the previews show it and the downloads compare it (E1.10, E3.3). A pure function, held apart from
/// <see cref="ContractCorrections"/> so that a use case that only checks a digest does not depend on the contract correction's
/// use case.
/// </summary>
public static class ContentDigest
{
    public static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
