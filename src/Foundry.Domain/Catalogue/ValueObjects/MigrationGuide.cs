namespace Foundry.Domain.Catalogue;

/// <summary>
/// The migration guide Foundry proposes for one breaking change of a version proposed (FR-304, FR-410, NFR-02): what it is
/// about, and its calls before and after in C# drawn from a verified example; none when no verified example illustrates the
/// change, the guide then proposed without call (Q3). Deterministic: no AI writes it (Q1).
/// </summary>
public sealed record MigrationGuide(GuideSubject Subject, MigrationCalls? Calls)
{
    public MigrationGuideId Id => Subject.Id;
}
