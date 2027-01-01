namespace Foundry.Application.Proposal;

/// <summary>What a team space asked a pull request for: each kind is asked, and closed, at addresses of its own.</summary>
public enum PullRequestKind
{
    /// <summary>The examples of a proposal.</summary>
    Proposal,

    /// <summary>The corrections an audit proposed of a contract.</summary>
    ContractCorrection,

    /// <summary>A contract brought in line with the traffic.</summary>
    ContractUpdate,

    /// <summary>A change of a contract an agent proposed, once accepted: that decision is final, so it is closed on its forge only.</summary>
    ContractEvolution,

    /// <summary>A file of the team folder.</summary>
    TeamFolder,

    /// <summary>The settings of the team space, which decide for everyone who works in it.</summary>
    TeamSettings,
}
