using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.Contract;

/// <summary>
/// The print of the text of a contract (FR-102, EP-001-S03): the SHA-256 of its UTF-8 bytes, in lower-case hexadecimal.
/// Two texts of the same print are the same contract: the audit at the pass of the catalogue audits again only a contract
/// whose print changed.
/// </summary>
public sealed record ContractPrint(string Digest)
{
    /// <summary>The print of this text.</summary>
    public static ContractPrint Of(string text) => new(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));

    /// <summary>Whether this print is the print of the contract last audited with success, none never being it.</summary>
    public bool IsTheAuditedOne(ContractPrint? audited) => this == audited;
}
