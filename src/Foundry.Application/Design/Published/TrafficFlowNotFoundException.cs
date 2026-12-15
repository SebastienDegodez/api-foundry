namespace Foundry.Application.Design.Published;

/// <summary>
/// The team space observed no exchange of this flow: there is nothing to consolidate (E2.4); another team's flow is never
/// found (§11 Isolation).
/// </summary>
public sealed class TrafficFlowNotFoundException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public TrafficFlowNotFoundException(string flow)
        : base("No traffic of " + flow + " in this team space")
    {
        Flow = flow;
    }

    public string Flow { get; }
}
