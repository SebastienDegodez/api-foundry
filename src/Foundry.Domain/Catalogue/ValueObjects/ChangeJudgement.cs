namespace Foundry.Domain.Catalogue;

/// <summary>
/// How <c>diff.classifier v1</c> judges a change, kept as it gives it, never reclassified (FR-301): its sign
/// (<c>removed</c>, <c>added</c>) and its verdict (<c>breaking</c>, <c>compatible</c>, <c>risky</c>).
/// </summary>
public sealed record ChangeJudgement(string Sign, string Verdict)
{
    private const string BreakingVerdict = "breaking";

    public bool IsBreaking() => Verdict == BreakingVerdict;
}
