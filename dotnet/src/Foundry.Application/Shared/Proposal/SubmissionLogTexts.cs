namespace Foundry.Application.Shared.Proposal;

/// <summary>The warning a submission writes, worded exactly as the Java <c>SubmitProposalHandler</c> worded it.</summary>
public static class SubmissionLogTexts
{
    /// <summary>The team's rule of automatic acceptance failed after the commit of a proposal.</summary>
    public static string RuleCouldNotAccept(string proposalId)
    {
        // Stryker disable once String : operator log text, not mutated (Sebastien, 2026-12-06)
        return "The team rule could not accept proposal " + proposalId + "; its items await a person";
    }
}
