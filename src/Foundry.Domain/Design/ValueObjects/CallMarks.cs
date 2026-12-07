using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What correlates an observed call: the value of the correlation header it carries and its trace id, either absent; a
/// value blank or longer than <see cref="Longest"/> characters reads as absent. Compared, never written (§11 Données).
/// </summary>
public sealed record CallMarks
{
    internal const int Longest = 256;

    public CallMarks(string? header, string? trace)
    {
        Header = Readable(header) ? header : null;
        Trace = Readable(trace) ? trace : null;
    }

    public string? Header { get; }

    public string? Trace { get; }

    private static bool Readable(string? value) => value is not null && !string.IsNullOrWhiteSpace(value) && value.Length <= Longest;
}
