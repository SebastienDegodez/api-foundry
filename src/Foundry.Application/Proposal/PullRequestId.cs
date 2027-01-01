using System.Security.Cryptography;
using System.Text;

namespace Foundry.Application.Proposal;

/// <summary>What names a pull request Foundry opened: a print of its address, so that whoever has one has the other.</summary>
public sealed record PullRequestId(string Value)
{
    public static PullRequestId Of(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return new PullRequestId(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(address.OriginalString)))[..32]);
    }
}
