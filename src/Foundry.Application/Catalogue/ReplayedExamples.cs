using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What a replay pull request writes (FR-302): the verified examples of the version in force, as Microcks holds them, to
/// write as examples of the version replayed, and how many verified examples were left out because the new version removes
/// their operation (Q1).
/// </summary>
public sealed record ReplayedExamples(IReadOnlyList<ReplayableExample> Written, int Withdrawn)
{
    /// <summary>
    /// The traffic samples it writes beside the verified examples, by operation touched (FR-302); none before any.
    /// </summary>
    public IReadOnlyList<TrafficSample> Samples { get; init; } = [];

    /// <summary>Whether it writes no example: then no replay pull request is written.</summary>
    public bool IsEmpty() => Written.Count == 0;

    /// <summary>
    /// What the catalogue keeps of its samples: their names and the calls they represent, by operation, dated (NFR-02).
    /// </summary>
    public SampledTraffic Traffic { get; init; } = SampledTraffic.None;

    /// <summary>
    /// What the catalogue keeps of them: the examples written by operation and name, the number left out and the
    /// samples (NFR-02).
    /// </summary>
    public ReplaySelection Selection() => new([.. Written.Select(example => example.ExampleOf())], Withdrawn) { Traffic = Traffic };

    /// <summary>
    /// The same examples with the traffic samples of each of the <paramref name="touched"/> operations, as
    /// <paramref name="traffic"/> observed them, taken at <paramref name="at"/> (FR-302, Q2, Q3): at most
    /// <see cref="TrafficSampleCap.Most"/> per operation, the classes of the most calls first, ties by the content of
    /// their sample, named after their rank and the calls of their class.
    /// </summary>
    public ReplayedExamples Sampling(IReadOnlyList<OperationKey> touched, ReplayTraffic traffic, DateTimeOffset at)
    {
        var written = new List<TrafficSample>();
        var sampled = new List<SampledOperation>();
        foreach (var operation in touched)
        {
            var classes = traffic.Samples.Where(sample => sample.Example.Operation == operation.Value).ToList();
            var chosen = TrafficSampleCap.Chosen([.. classes.Select(sample => sample.Calls)], [.. classes.Select(sample => sample.Content())])
                .Select(position => classes[position]).ToList();
            var counted = traffic.Calls.FirstOrDefault(calls => calls.Operation == operation.Value)?.Calls ?? 0;
            sampled.Add(SampledOperation.Of(operation, [.. chosen.Select(sample => sample.Calls)], counted));
            written.AddRange(chosen.Select((sample, rank) => sample with { Example = sample.Example with { Example = ReplayNames.OfSample(rank + 1, sample.Calls) } }));
        }

        return this with { Samples = written, Traffic = new SampledTraffic(at, sampled.ToValueList()) };
    }
}
