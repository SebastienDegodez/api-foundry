namespace Foundry.Domain.Proposal;

/// <summary>
/// How a pull request Foundry opened is reached (E1.5, E4.3): its address, and the number and head commit that pin it.
/// The address is compared by its original text, as Java's <c>URI.equals</c> does: <see cref="Uri.Equals(Uri?)"/>
/// ignores the fragment and the user info.
/// </summary>
public sealed record PullRequestHandle(Uri Address, PullRequestPin Pin)
{
    public bool Equals(PullRequestHandle? other) =>
        other is not null && Address.OriginalString == other.Address.OriginalString && Pin.Equals(other.Pin);

    public override int GetHashCode() => HashCode.Combine(Address.OriginalString, Pin);
}
