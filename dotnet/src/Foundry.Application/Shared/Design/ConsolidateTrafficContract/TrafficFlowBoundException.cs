using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// A rule binds this flow to one of the team's own or common contracts: it has a contract, Foundry compares it with that
/// contract instead of consolidating one (E2.4).
/// </summary>
public sealed class TrafficFlowBoundException : Exception
{
    public TrafficFlowBoundException(string flow, ApiIdentity api)
        : base(flow + " is bound to " + api.DisplayName())
    {
        Flow = flow;
        Api = api;
    }

    public string Flow { get; }

    public ApiIdentity Api { get; }
}
