using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The address of Foundry's review page, as configured for the deployment: a pull request links each breaking change
/// to its review there (E1.20), never to an address a request named.
/// </summary>
public sealed record ReviewPage(Uri Address)
{
    public Uri Address { get; } = Address ?? throw new ArgumentNullException(nameof(Address));

    /// <summary><c>&lt;address&gt;?proposal=&lt;id&gt;#&lt;operation&gt; &lt;item name&gt;</c>, each part percent-encoded (RFC 3986).</summary>
    public string LinkTo(ProposalId proposal, ReviewItemKey key)
    {
        return Address.OriginalString + "?proposal=" + Uri.EscapeDataString(proposal.Value) + "#"
            + Uri.EscapeDataString(key.Operation.Value + " " + key.ItemName.Value);
    }
}
