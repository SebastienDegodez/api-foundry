using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The fixes the compiler of the person accepts (FR-505): <paramref name="write"/> puts the text of a file in the copy, and
/// <paramref name="compile"/> compiles it, given the rank of the trial. Those it refuses are taken away and the others compiled
/// again, <see cref="Trials"/> times at most; then none is proposed.
/// </summary>
internal sealed class FixTrials(Action<SourceFile, string> write, Func<int, Task<CompilerRun>> compile)
{
    public const int Trials = 3;

    public async Task<CallFixes> AcceptedAsync(CallFixes fixes, CompilerRuns runs, CompilerWarnings warned)
    {
        for (var trial = 0; trial < Trials && fixes.Count() > 0; trial++)
        {
            var files = fixes.Files();
            files.ToList().ForEach(file => write(file.Read, file.Text));
            var accepted = fixes.Accepted(runs, warned, await compile(trial));
            if (accepted.Count() == fixes.Count())
            {
                return fixes;
            }
            files.ToList().ForEach(file => write(file.Read, file.Read.Text));
            fixes = accepted;
        }
        return fixes.Refused();
    }
}
