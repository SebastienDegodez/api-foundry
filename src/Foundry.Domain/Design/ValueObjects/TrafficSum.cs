namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of every replica of a team space added up (FR-102, FR-103): since when the oldest of them counts,
/// none without any, and the counts of each API, its hours and replicas together.
/// </summary>
public sealed class TrafficSum
{
    private readonly CountingSince? since;
    private readonly CountsByApi apis;

    private TrafficSum(CountingSince? since, CountsByApi apis)
    {
        this.since = since;
        this.apis = apis;
    }

    public static TrafficSum None() => new(null, CountsByApi.None());

    /// <summary>Tells the recording since when the counts added up count, when some replica counted, then each API and its counts.</summary>
    public void RecordTo(ITrafficSumRecording recording)
    {
        if (since is { } start)
        {
            recording.Since(start);
        }

        apis.RecordTo(recording);
    }

    /// <summary>This sum and these hours of counts of a replica that counts since then.</summary>
    internal TrafficSum Plus(CountingSince countingSince, HourlyCounts hours) =>
        new(since?.Earliest(countingSince) ?? countingSince, hours.AddTo(apis));
}
