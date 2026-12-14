using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The checks of E1.10 whose report was awaited already: the domain asks for the report of the candidate it freezes
/// synchronously, and the use case read it asynchronously first (<see cref="IDeliveryChecks.CheckAsync"/>). It answers that
/// report; the domain still refuses a report that is not the candidate's (P-I5).
/// </summary>
internal sealed class AwaitedChecks(CheckReport report) : IDeliveryChecks
{
    public CheckReport Check(DeliveryCandidate candidate) => report;
}
