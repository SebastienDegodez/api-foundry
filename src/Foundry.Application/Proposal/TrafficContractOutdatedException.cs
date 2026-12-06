namespace Foundry.Application.Proposal;

/// <summary>
/// The OpenAPI previewed from the flow is no longer kept: never previewed, past its time or pushed out by newer previews;
/// nothing is delivered (E1.10), the person previews again.
/// </summary>
public sealed class TrafficContractOutdatedException : Exception
{
    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public TrafficContractOutdatedException(string flow)
        : base("The contract of " + flow + " changed since it was previewed")
    {
        Flow = flow;
    }

    public string Flow { get; }
}
