namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published record: what a team space's <c>config.yaml</c> lets Foundry decide on its own (E4.3, E1.13, E5.3). The
/// confidence threshold (0.80 when the key is absent) and whether it is written validly: a value that is not a
/// threshold, or a file that cannot be read, gives 0.80 not valid. Automatic acceptance only by <c>autoAccept: true</c>,
/// automatic merge only by <c>autoMerge: true</c> while automatic acceptance is allowed; deny by default. Evolution rule:
/// additions only.
/// </summary>
public sealed record AutomaticRules(decimal Threshold, bool ThresholdValid, bool AcceptanceAllowed, bool MergeAllowed);
