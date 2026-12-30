using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// A rule binds every call of this flow to one of the team's own or common contracts: Foundry compares each call with its
/// contract instead of consolidating one (E2.4).
/// </summary>
public sealed class TrafficFlowBoundException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public TrafficFlowBoundException(string flow, ValueList<ApiIdentity> apis)
        : base(flow + " is bound to " + string.Join(", ", apis.Select(api => api.DisplayName())))
    {
        Flow = flow;
        Apis = apis;
    }

    public string Flow { get; }

    /// <summary>Every API its calls are bound to, in the order of their first call.</summary>
    public ValueList<ApiIdentity> Apis { get; }
}
