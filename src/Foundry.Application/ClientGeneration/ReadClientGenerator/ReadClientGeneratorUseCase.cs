using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadClientGeneratorQuery"/> (FR-411, EP-004-S02 AC-05): Kiota, the version Foundry pins, and the
/// packages of the .NET client as Kiota lists them at that version, the same for every API of the catalogue; with the last
/// successful proof of that very version (FR-404, EP-004-S03): its date, the reference contract and the number of its
/// verified examples, stale when older than <c>staleAfter</c>, the staleness threshold of the portal (Q2). The proof of
/// another version, the one before a change of Kiota, is never shown as the proof of the version pinned.
/// </summary>
public sealed class ReadClientGeneratorUseCase(IPinnedClientGenerator pinned, IGeneratorProofs proofs, TimeSpan staleAfter, TimeProvider clock)
{
    public const string Generator = PinnedGenerator.Name;

    public ClientGeneratorViewModel Handle(ReadClientGeneratorQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var generator = pinned.Generator();
        return new ClientGeneratorViewModel(
            Generator,
            generator.Version.Value,
            [new ClientLanguageViewModel(ClientLanguage.CSharp.Value, pinned.PackagesOf(ClientLanguage.CSharp))])
        {
            Proof = ProofOf(generator),
        };
    }

    private GeneratorProofViewModel? ProofOf(PinnedGenerator generator)
    {
        var proof = proofs.Last();
        return proof is not null && proof.Proves(generator)
            ? new GeneratorProofViewModel(proof.Run.ProvedAt, proof.Run.Contract.Name, proof.Run.Contract.Examples, proof.Run.IsOlderThan(staleAfter, clock.GetUtcNow()))
            : null;
    }
}
