namespace Foundry.Domain.Design;

/// <summary>
/// The values drawn again for one path parameter, each drawn once however many examples look for one: a pattern whose texts
/// are long to write, or all taken, costs its draws once per design (PRD §5).
/// </summary>
internal sealed class RememberedDraws(IEnumerable<ResolvedValue> draws)
{
    private readonly List<ResolvedValue> drawn = [];
    private readonly IEnumerator<ResolvedValue> next = draws.GetEnumerator();

    /// <summary>The values already drawn, then the next ones, drawn as they are asked for.</summary>
    internal IEnumerable<ResolvedValue> Values()
    {
        for (var index = 0; index < drawn.Count || Draws(); index++)
        {
            yield return drawn[index];
        }
    }

    private bool Draws()
    {
        if (!next.MoveNext())
        {
            return false;
        }

        drawn.Add(next.Current);
        return true;
    }
}
