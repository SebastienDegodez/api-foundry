namespace Foundry.Domain.Catalogue;

/// <summary>One change of an operation, with the judgement of <c>diff.classifier v1</c> (FR-301).</summary>
public sealed record OperationChange(ChangeSite Site, ChangeJudgement Judgement)
{
    /// <summary>Whether it breaks a consumer.</summary>
    public bool IsBreaking() => Judgement.IsBreaking();

    /// <summary>What identifies it: where it sits, what changed and its sign.</summary>
    internal IEnumerable<string> Fingerprint() => [.. Site.Fingerprint(), .. Judgement.Fingerprint()];
}
