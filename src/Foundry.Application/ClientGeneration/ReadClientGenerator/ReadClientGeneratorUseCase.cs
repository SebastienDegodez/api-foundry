using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadClientGeneratorQuery"/> (FR-411, EP-004-S02 AC-05): Kiota, the version Foundry pins, and for each
/// language delivered the packages of its client as Kiota lists them at that version, the same for every API of the catalogue;
/// with the last successful proof of that very version in that language (FR-404, EP-004-S03): its date, the reference contract
/// and the number of its verified examples, stale when older than <c>staleAfter</c>, the staleness threshold of the portal (Q2).
/// The proof of another version, the one before a change of Kiota, is never shown as the proof of the version pinned. The
/// commands of a language offered only once proved are left out until then; each language stands on its own proof alone.
/// </summary>
public sealed class ReadClientGeneratorUseCase(IPinnedClientGenerator pinned, IGeneratorProofs proofs, TimeSpan staleAfter, TimeProvider clock)
{
    public const string Generator = PinnedGenerator.Name;

    private const string Command = "foundry client generate {api}";

    public ClientGeneratorViewModel Handle(ReadClientGeneratorQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var generator = pinned.Generator();
        return new ClientGeneratorViewModel(Generator, generator.Version.Value, [.. ClientLanguage.Delivered.Select(language => LanguageOf(generator, language))]);
    }

    private ClientLanguageViewModel LanguageOf(PinnedGenerator generator, ClientLanguage language)
    {
        var proof = proofs.LastOf(language) is { } last && last.Proves(generator) ? last : null;
        return new ClientLanguageViewModel(language.Value, pinned.PackagesOf(language))
        {
            Proof = proof is null ? null : ViewOf(proof.Run),
            Commands = proof is null && language.OfferedOnceProved ? null : CommandsOf(language),
        };
    }

    private GeneratorProofViewModel ViewOf(ProofRun run) =>
        new(run.ProvedAt, run.Contract.Name, run.Contract.Examples, run.IsOlderThan(staleAfter, clock.GetUtcNow()));

    private static ClientCommandsViewModel CommandsOf(ClientLanguage language) =>
        new($"{Command} --lang {language.Value}", $"{Command} --ops {{operation}} --lang {language.Value}");
}
