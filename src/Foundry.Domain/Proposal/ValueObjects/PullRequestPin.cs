namespace Foundry.Domain.Proposal;

/// <summary>
/// What pins a pull request Foundry opened (E4.3): the number the forge gave it and the commit Foundry pushed as its
/// head. An automatic merge takes only this pull request at this head: the head the delivery checks and the secret
/// check saw, never a commit pushed afterwards.
/// </summary>
public sealed record PullRequestPin(string Number, MergeCommit Head)
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public string Number { get; } = string.IsNullOrWhiteSpace(Number)
        ? throw new ArgumentException("A pull request has a number", nameof(Number))
        : Number;

    public bool Pins(string otherNumber, string otherHead)
    {
        return Number == otherNumber && Head.Value == otherHead;
    }
}
