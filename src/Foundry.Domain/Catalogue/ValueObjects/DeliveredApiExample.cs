using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One example of an API a merged pull request delivered (FR-104): which example of which operation, and its trace, how it
/// was made, who endorsed it and its last test in Microcks. Names, codes and dates only (NFR-02).
/// </summary>
public sealed record DeliveredApiExample(ExampleOfOperation Example, ExampleTrace Trace)
{
    /// <summary>Whether a person reviewed it: not when the team's rule accepted it.</summary>
    public bool ByAPerson() => Trace.Endorsement.Reviewer is not null;

    /// <summary>When its pull request merged.</summary>
    public DateTimeOffset DeliveredAt() => Trace.Endorsement.DeliveredAt;

    /// <summary>When its last test in Microcks was launched (EP-001-S13); none when no test replayed it.</summary>
    public DateTimeOffset? ReplayedAt() => Trace.Replay?.At;

    /// <summary>Whether it is an example of this operation.</summary>
    public bool Of(OperationKey operation) => Example.Operation == operation;

    /// <summary>Whether the traffic observed gave it (<see cref="ExampleAnswer.Observed"/>).</summary>
    public bool Observed() => Trace.Making.Answer.Observed();

    /// <summary>The kinds of origin of the values Microcks holds under its name; none when they may be those of another delivery (<see cref="ExampleDelivery"/>).</summary>
    internal ValueList<string> OriginsHeld() => Trace.Endorsement.Delivery.IsReplayedBy(Trace.Replay) ? Trace.Making.Origins : [];

    /// <summary>Whether its last test in Microcks passed (EP-001-S13); not when no test replayed it.</summary>
    public bool ReplayedWithSuccess() => Trace.Replay?.Passed() ?? false;

    /// <summary>
    /// Whether it is verified (FR-104, EP-001-S13): a person reviewed it and its last test in Microcks passed, both required;
    /// never one the team's rule accepted.
    /// </summary>
    public bool Verified() => ByAPerson() && ReplayedWithSuccess();
}
