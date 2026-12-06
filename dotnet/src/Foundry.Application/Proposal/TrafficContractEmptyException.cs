namespace Foundry.Application.Proposal;

/// <summary>
/// The OpenAPI consolidated from the flow has no operation: no path pattern of the flow is confirmed yet (E2.12); nothing
/// is delivered.
/// </summary>
public sealed class TrafficContractEmptyException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public TrafficContractEmptyException(string flow)
        : base("The contract of " + flow + " has no operation yet")
    {
        Flow = flow;
    }

    public string Flow { get; }
}
