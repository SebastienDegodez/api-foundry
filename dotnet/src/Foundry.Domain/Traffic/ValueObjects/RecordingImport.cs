namespace Foundry.Domain.Traffic;

/// <summary>
/// What one recording gives the log of a team space: the exchanges of its calls in scope and the entries it ignored
/// (E2.17).
/// </summary>
public sealed record RecordingImport(Exchanges Exchanges, IgnoredEntries Ignored)
{
    /// <summary>Its exchanges as a reception of the same model as an export's.</summary>
    public Reception Reception() => new(Exchanges, new IgnoredSpans(0));

    /// <summary>Whether it gives the log any exchange.</summary>
    public bool Any => Exchanges.Count > 0;
}
