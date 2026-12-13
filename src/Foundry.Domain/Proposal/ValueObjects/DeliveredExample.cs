namespace Foundry.Domain.Proposal;

/// <summary>
/// An example a pull request delivers, as the delivered examples journal keeps it (FR-104): which example of which API,
/// and how it was made and reviewed. No value of the example (NFR-02).
/// </summary>
public sealed record DeliveredExample(ExampleSubject Subject, ExampleReview Review)
{
    /// <summary>The same example answering this status.</summary>
    internal DeliveredExample Answering(string? status)
    {
        return this with { Review = Review with { Production = Review.Production.Answering(status) } };
    }
}
