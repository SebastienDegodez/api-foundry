namespace Foundry.Domain.Proposal;

/// <summary>
/// The title and body of a pull request description (E1.10): as a person wrote them, or as Foundry wrote them when
/// nobody edited them.
/// </summary>
public sealed record PullRequestText(PullRequestTitle Title, PullRequestBody Body)
{
    public PullRequestText(string title, string body)
        : this(new PullRequestTitle(title), new PullRequestBody(body))
    {
    }
}
