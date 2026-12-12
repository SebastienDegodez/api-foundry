namespace Foundry.Domain.Catalogue;

/// <summary>
/// The verdict <c>diff.classifier v1</c> gives a change, as it writes it (<c>breaking</c>, <c>compatible</c>,
/// <c>risky</c>), kept, never reclassified (FR-301).
/// </summary>
public sealed record ChangeVerdict(string Text)
{
    private const string Breaking = "breaking";

    /// <summary>Whether the change breaks a consumer.</summary>
    public bool IsBreaking() => Text == Breaking;
}
