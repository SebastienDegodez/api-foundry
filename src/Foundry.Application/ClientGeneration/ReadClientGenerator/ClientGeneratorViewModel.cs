namespace Foundry.Application.ClientGeneration;

/// <summary>The client generator pinned, its version, and for each language delivered the packages its client needs, the same for every API.</summary>
public sealed record ClientGeneratorViewModel(string Generator, string Version, IReadOnlyList<ClientLanguageViewModel> Languages);

/// <summary>A language delivered, as Kiota names it, and the packages a project adds to build its client.</summary>
public sealed record ClientLanguageViewModel(string Language, IReadOnlyList<ClientPackage> Packages);
