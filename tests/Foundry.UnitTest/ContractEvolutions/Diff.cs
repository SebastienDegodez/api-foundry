using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.ContractEvolutions;

/// <summary>A difference as a reviewer reads it: each line after <c>-</c>, <c>+</c> or a space.</summary>
internal static class Diff
{
    public static IEnumerable<string> Of(LineDifferences lines) => lines.Stream().Select(line => line.Change switch
    {
        LineChange.Added => "+",
        LineChange.Removed => "-",
        _ => " ",
    } + line.Text);
}
