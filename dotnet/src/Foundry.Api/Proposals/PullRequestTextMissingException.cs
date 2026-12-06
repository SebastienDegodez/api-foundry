namespace Foundry.Api.Proposals;

/// <summary>Refusal of a pull request description edit whose request carries no text (400).</summary>
internal sealed class PullRequestTextMissingException() : Exception(Reason)
{
    public const string Reason = "PullRequestTextMissing";
}
