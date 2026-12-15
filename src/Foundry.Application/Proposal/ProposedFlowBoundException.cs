using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Stands in, in Proposal and decision, for Test design's TrafficFlowBoundException (E2.4).
/// Refusal: a rule binds this flow to one of the team's own or common contracts, it has a contract and Foundry compares it
/// with that contract instead of consolidating one. The adapter that reads Test design translates its refusal into this one,
/// so that Proposal and decision catches only its own.
/// </summary>
public sealed class ProposedFlowBoundException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public ProposedFlowBoundException(string flow, ApiIdentity api, Exception cause)
        : base(flow + " is bound to " + api.DisplayName(), cause)
    {
        Flow = flow;
        Api = api;
    }

    public string Flow { get; }

    public ApiIdentity Api { get; }
}
