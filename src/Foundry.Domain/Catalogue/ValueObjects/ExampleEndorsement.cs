namespace Foundry.Domain.Catalogue;

/// <summary>
/// The person who reviewed an example and when (none when the team's rule accepted it), and its delivery.
/// </summary>
public sealed record ExampleEndorsement(ExampleReviewer? Reviewer, ExampleDelivery Delivery)
{
    /// <summary>An example whose pull request merged then, which is not known to be the first to deliver it.</summary>
    public ExampleEndorsement(ExampleReviewer? reviewer, DateTimeOffset deliveredAt)
        : this(reviewer, new ExampleDelivery(deliveredAt, false))
    {
    }

    /// <summary>When its pull request merged.</summary>
    public DateTimeOffset DeliveredAt => Delivery.At;
}
