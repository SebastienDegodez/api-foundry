using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// A rule binds this flow to one of the team's own or common contracts: it has a contract, Foundry compares it with that
/// contract instead of consolidating one (E2.4).
/// </summary>
public sealed class TrafficFlowBoundException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public TrafficFlowBoundException(string flow, ApiIdentity api)
        : base(flow + " is bound to " + api.DisplayName())
    {
        Flow = flow;
        Api = api;
    }

    public string Flow { get; }

    public ApiIdentity Api { get; }
}
