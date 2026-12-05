namespace Foundry.Domain.Traffic;

/// <summary>
/// How many entries of a recording gave no exchange: no HTTP call (a request the browser cancelled), or a call to a host
/// no contract of the team space is served at (E2.17).
/// </summary>
public sealed record IgnoredEntries(int Count)
{
    public IgnoredEntries Plus(long more) => new(Count + (int)more);
}
