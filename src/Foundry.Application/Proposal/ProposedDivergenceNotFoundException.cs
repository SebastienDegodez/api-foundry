using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.Proposal;

/// <summary>
/// Stands in, in Proposal and decision, for Contract governance's ContractDeparturesNotFoundException. Refusal: the team
/// space sees no divergence of that API, so no contract update is previewed or proposed for it (§11 Isolation): another team's
/// API answers the same. The adapter that reads Contract governance translates its refusal into this one, so that Proposal
/// and decision catches only its own. Its message is the reason code.
/// </summary>
public sealed class ProposedDivergenceNotFoundException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DivergenceNotFound";

    public ProposedDivergenceNotFoundException(string api, Exception cause)
        : base(Reason, cause) => Api = api;

    /// <summary>The API asked.</summary>
    public string Api { get; }
}
