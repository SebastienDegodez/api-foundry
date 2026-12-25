using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The Git identity of a file's content (E5.3): the SHA-1 of <c>blob &lt;length&gt;\0&lt;bytes&gt;</c>, as Git,
/// GitHub and Azure DevOps name a blob. Shared kernel.
/// </summary>
public sealed record BlobId(string Value)
{
    [SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "A git blob is identified by the SHA-1 of its content; this is not a security use.")]
    public static BlobId Of(string text)
    {
        byte[] content = Encoding.UTF8.GetBytes(text);
        byte[] header = Encoding.ASCII.GetBytes("blob " + content.Length + "\0");
        return new BlobId(Convert.ToHexStringLower(SHA1.HashData([.. header, .. content])));
    }
}
