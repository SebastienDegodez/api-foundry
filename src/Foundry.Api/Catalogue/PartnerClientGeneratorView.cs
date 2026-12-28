using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The generator of the typed clients as « Vos outils » shows it to a partner (EP-006-S10, AC-04): its version, and each language
/// with its commands, how far Kiota has brought it and whether Foundry proved it. The proofs themselves are not told: they name
/// contracts of the platform.
/// </summary>
internal sealed record PartnerClientGeneratorView(string Generator, string Version, IReadOnlyList<PartnerClientLanguageView> Languages)
{
    public static PartnerClientGeneratorView Of(ClientGeneratorViewModel generator) =>
        new(generator.Generator, generator.Version, [.. generator.Languages
            .Select(language => new PartnerClientLanguageView(language.Language, language.Maturity, language.Proof is not null, language.Packages, language.Commands))]);
}

/// <summary>A language a partner may generate in: the packages their project adds, and the commands to copy.</summary>
internal sealed record PartnerClientLanguageView(string Language, ClientMaturity Maturity, bool Proved, IReadOnlyList<ClientPackage> Packages, ClientCommandsViewModel Commands);
