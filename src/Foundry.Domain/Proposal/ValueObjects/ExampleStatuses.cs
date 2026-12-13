namespace Foundry.Domain.Proposal;

/// <summary>
/// The status of the response of each example a pull request delivers, by its operation and name, as the APIExamples files of
/// the delivery give them (FR-104): what the delivered examples journal keeps of each example besides its technique.
/// </summary>
public sealed class ExampleStatuses
{
    private readonly IReadOnlyDictionary<ReviewItemKey, string> statuses;

    public ExampleStatuses(IReadOnlyDictionary<ReviewItemKey, string> statuses)
    {
        this.statuses = statuses;
    }

    /// <summary>No status known: a delivery without APIExamples file.</summary>
    public static ExampleStatuses None { get; } = new(new Dictionary<ReviewItemKey, string>());

    /// <summary>The example with the status of its response, none when the files give none.</summary>
    internal DeliveredExample Answered(DeliveredExample example)
    {
        return example.Answering(statuses.GetValueOrDefault(example.Subject.Key));
    }
}
