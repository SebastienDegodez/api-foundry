namespace Foundry.Domain.Catalogue;

/// <summary>
/// How <c>diff.classifier v1</c> judges a change, kept as it gives it, never reclassified (FR-301): its sign
/// (<c>removed</c>, <c>added</c>) and its verdict (<c>breaking</c>, <c>compatible</c>, <c>risky</c>).
/// </summary>
public sealed record ChangeJudgement(ChangeSign Sign, ChangeVerdict Verdict)
{
    public bool IsBreaking() => Verdict.IsBreaking();

    /// <summary>Whether its sign is this one (<c>removed</c>, <c>added</c>).</summary>
    internal bool IsSigned(string sign) => Sign.Text == sign;

    internal IEnumerable<string> Fingerprint() => [Sign.Text];
}
