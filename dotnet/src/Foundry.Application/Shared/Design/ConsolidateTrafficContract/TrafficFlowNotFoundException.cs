namespace Foundry.Application.Shared.Design;

/// <summary>
/// The team space observed no exchange of this flow: there is nothing to consolidate (E2.4); another team's flow is never
/// found (§11 Isolation).
/// </summary>
public sealed class TrafficFlowNotFoundException : Exception
{
    public TrafficFlowNotFoundException(string flow)
        : base("No traffic of " + flow + " in this team space")
    {
        Flow = flow;
    }

    public string Flow { get; }
}
