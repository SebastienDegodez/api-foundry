using System.Text;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The address of Foundry's review page, as configured for the deployment: a pull request links each breaking change
/// to its review there (E1.20), never to an address a request named.
/// </summary>
public sealed record ReviewPage(Uri Address)
{
    public Uri Address { get; } = Address ?? throw new ArgumentNullException(nameof(Address));

    /// <summary><c>&lt;address&gt;?proposal=&lt;id&gt;#&lt;operation&gt; &lt;item name&gt;</c>, encoded.</summary>
    public string LinkTo(ProposalId proposal, ReviewItemKey key)
    {
        return Address.OriginalString + "?proposal=" + Encoded(proposal.Value) + "#"
            + Encoded(key.Operation.Value + " " + key.ItemName.Value);
    }

    /// <summary>Java's <c>URLEncoder.encode</c> in UTF-8, a space written <c>%20</c>.</summary>
    private static string Encoded(string text)
    {
        StringBuilder encoded = new();
        foreach (byte octet in Encoding.UTF8.GetBytes(text))
        {
            if (octet is (>= (byte)'a' and <= (byte)'z') or (>= (byte)'A' and <= (byte)'Z') or (>= (byte)'0' and <= (byte)'9')
                or (byte)'.' or (byte)'-' or (byte)'*' or (byte)'_')
            {
                encoded.Append((char)octet);
            }
            else
            {
                encoded.Append('%').Append(octet.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        return encoded.ToString();
    }
}
