namespace Foundry.Domain.ClientGeneration;

/// <summary>The breaking changes of a migration and what each touches of the client, first-class collection (FR-505).</summary>
public sealed class ChangeTraces(IEnumerable<ChangeTrace> traces)
{
    private readonly IReadOnlyList<ChangeTrace> traces = [.. traces];

    /// <summary>The changes these findings of one line are about: for each finding, those it names the most surely; none when it names none.</summary>
    public IReadOnlyList<ClassifiedChange> TouchedBy(IEnumerable<CompilerFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);
        var named = findings.SelectMany(finding => Surest(finding.Words)).ToHashSet();
        return [.. traces.Select(trace => trace.Change).Where(named.Contains)];
    }

    /// <summary>The changes but those of this set.</summary>
    public IReadOnlyList<ClassifiedChange> Except(IEnumerable<ClassifiedChange> touching) => [.. traces.Select(trace => trace.Change).Except(touching)];

    private IEnumerable<ClassifiedChange> Surest(CompilerWords words)
    {
        var surest = traces.Select(trace => trace.NamedBy(words)).DefaultIfEmpty().Max();
        return traces.Where(trace => surest > 0 && trace.NamedBy(words) == surest).Select(trace => trace.Change);
    }
}
