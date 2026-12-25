using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The print of the contract of a partner mock (FR-604), the SHA-256 of its text: a mock is up to date when the contract
/// Microcks serves has the print of the last one written for the company, not when their versions or their counts are the same.
/// </summary>
public sealed record PartnerMockPrint(string Digest)
{
    public static PartnerMockPrint Of(string contract) => new(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(contract))));
}
