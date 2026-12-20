namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The client generator pinned, its version, and for each language delivered the packages its client needs, the same for
/// every API; and the last successful proof of that version, none when the pinned version was never proved (FR-404).
/// </summary>
public sealed record ClientGeneratorViewModel(string Generator, string Version, IReadOnlyList<ClientLanguageViewModel> Languages)
{
    public GeneratorProofViewModel? Proof { get; init; }
}

/// <summary>A language delivered, as Kiota names it, and the packages a project adds to build its client.</summary>
public sealed record ClientLanguageViewModel(string Language, IReadOnlyList<ClientPackage> Packages);

/// <summary>
/// The last successful proof of the version pinned (EP-004-S03): when, on which reference contract and with how many of its
/// verified examples; stale beyond the staleness threshold of the portal (Q2).
/// </summary>
public sealed record GeneratorProofViewModel(DateTimeOffset ProvedAt, string Contract, int Examples, bool Stale);
