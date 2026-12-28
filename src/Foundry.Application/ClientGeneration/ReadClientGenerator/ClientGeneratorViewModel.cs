using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>The client generator pinned, its version, and what the « SDK » tab shows of each language the instance offers, in their order.</summary>
public sealed record ClientGeneratorViewModel(string Generator, string Version, IReadOnlyList<ClientLanguageViewModel> Languages);

/// <summary>A language offered, as Kiota names it, and the packages a project adds to build its client, the same for every API.</summary>
/// <param name="Maturity">How far Kiota says it has brought that language.</param>
/// <param name="Commands">The commands to copy, whether the language is proved or not.</param>
public sealed record ClientLanguageViewModel(string Language, ClientMaturity Maturity, IReadOnlyList<ClientPackage> Packages, ClientCommandsViewModel Commands)
{
    /// <summary>The last successful proof of the version pinned in that language; none when it was never proved in it (FR-404).</summary>
    public GeneratorProofViewModel? Proof { get; init; }
}

/// <summary>
/// The commands that generate a client in a language, of the whole API and of the operations called alone: <c>{api}</c> and
/// <c>{operation}</c> stand for the name of the API and the <c>operationId</c>, each written as a shell reads a word.
/// </summary>
public sealed record ClientCommandsViewModel(string Client, string Operations);

/// <summary>
/// The last successful proof of the version pinned (EP-004-S03): when, on which reference contract and with how many of its
/// verified examples; stale beyond the staleness threshold of the portal (Q2).
/// </summary>
public sealed record GeneratorProofViewModel(DateTimeOffset ProvedAt, string Contract, int Examples, bool Stale);
