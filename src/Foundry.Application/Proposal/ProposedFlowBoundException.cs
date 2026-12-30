using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Stands in, in Proposal and decision, for Test design's TrafficFlowBoundException (E2.4).
/// Refusal: a rule binds every call of this flow to one of the team's own or common contracts, and Foundry compares each call
/// with its contract instead of consolidating one. The adapter that reads Test design translates its refusal into this one,
/// so that Proposal and decision catches only its own.
/// </summary>
public sealed class ProposedFlowBoundException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public ProposedFlowBoundException(string flow, ValueList<ApiIdentity> apis, Exception cause)
        : base(flow + " is bound to " + string.Join(", ", apis.Select(api => api.DisplayName())), cause)
    {
        Flow = flow;
        Apis = apis;
    }

    public string Flow { get; }

    /// <summary>Every API its calls are bound to, in the order of their first call.</summary>
    public ValueList<ApiIdentity> Apis { get; }
}
