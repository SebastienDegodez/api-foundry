using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Lines of a file before a change and after it, without those left as they are at either end (FR-505); none before when lines are only added, none after when they are only removed.</summary>
public sealed record ChangedLines(ValueList<string> Before, ValueList<string> After)
{
    internal static ChangedLines Of(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        var same = before.Zip(after).TakeWhile(lines => lines.First == lines.Second).Count();
        var (old, made) = (before.Skip(same).ToList(), after.Skip(same).ToList());
        var ending = Enumerable.Reverse(old).Zip(Enumerable.Reverse(made)).TakeWhile(lines => lines.First == lines.Second).Count();
        return new ChangedLines(old.SkipLast(ending).ToValueList(), made.SkipLast(ending).ToValueList());
    }
}
