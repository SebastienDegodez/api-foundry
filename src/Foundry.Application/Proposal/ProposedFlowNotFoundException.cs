using Foundry.Application.Design.Published;

namespace Foundry.Application.Proposal;

/// <summary>
/// Stands in, in Proposal and decision, for Test design's TrafficFlowNotFoundException (E2.4).
/// Refusal: the team space observed no exchange of this flow, there is nothing to consolidate; another team's flow is never
/// found (§11 Isolation). The adapter that reads Test design translates its refusal into this one.
/// </summary>
public sealed class ProposedFlowNotFoundException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public ProposedFlowNotFoundException(string flow, Exception cause)
        : base("No traffic of " + flow + " in this team space", cause)
    {
        Flow = flow;
    }

    public string Flow { get; }
}
