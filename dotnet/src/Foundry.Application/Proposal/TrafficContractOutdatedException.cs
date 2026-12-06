namespace Foundry.Application.Proposal;

/// <summary>
/// The OpenAPI previewed from the flow is no longer kept: never previewed, past its time or pushed out by newer previews;
/// nothing is delivered (E1.10), the person previews again.
/// </summary>
public sealed class TrafficContractOutdatedException : Exception
{
    public TrafficContractOutdatedException(string flow)
        : base("The contract of " + flow + " changed since it was previewed")
    {
        Flow = flow;
    }

    public string Flow { get; }
}
