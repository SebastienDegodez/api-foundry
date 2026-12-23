namespace Foundry.Domain.ClientGeneration;

/// <summary>How the portal classified a change, kept and never classified again: its sign (<c>removed</c>, <c>added</c>) and its verdict (<c>breaking</c>, <c>compatible</c>, <c>risky</c>) (FR-301).</summary>
public sealed record ChangeRuling(string Sign, string Verdict)
{
    private const string Breaking = "breaking";

    public bool IsBreaking() => Verdict == Breaking;
}
