namespace Foundry.Domain.Design;

/// <summary>The calls an API may take, in arrival order (E2.18).</summary>
public sealed class CoverageCalls
{
    private readonly IReadOnlyList<CoverageCall> calls;

    public CoverageCalls(IEnumerable<CoverageCall> calls)
    {
        this.calls = [.. calls];
    }

    internal IEnumerable<CoverageCall> Stream() => calls;
}
