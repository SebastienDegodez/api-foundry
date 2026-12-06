using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ListPathPatternsUseCase"/>: the path patterns of a team space, in the order the first call of
/// each arrived, at most <see cref="PathPatterns.Shown"/>, and how many more were not listed; the algorithm that named
/// them; the contract sources that did not answer, so their contracts did not name this time; the team space's path
/// decisions, most recent first (E2.8, E2.12).
/// </summary>
public sealed record PathPatternListViewModel(
    AlgorithmReference Algorithm,
    ValueList<ObservedPathPattern> Patterns,
    int Hidden,
    ValueList<string> Unreached,
    ValueList<PathPatternDecided> Decisions)
{
    /// <summary>The pattern written so, among those of the team space now.</summary>
    public ObservedPathPattern? Find(string text) => Patterns.FirstOrDefault(observed => observed.Pattern.Text() == text);
}

/// <summary>
/// One pattern of a team space's traffic: the pattern with its parameters and their origins, its status, how many calls it
/// holds and the first paths it holds, at most three (E2.8, E2.12).
/// </summary>
public sealed record ObservedPathPattern(PathPattern Pattern, PatternStatus Status, int Calls, ValueList<string> Observed);
