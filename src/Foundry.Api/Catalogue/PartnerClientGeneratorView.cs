using Foundry.Application.ClientGeneration;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The generator of the typed clients as « Vos outils » shows it to a partner (EP-006-S10, AC-04): its version, and the languages
/// whose commands may be copied alone. A language that waits for its proof is left out, and the proofs are not told: they name
/// contracts of the platform.
/// </summary>
internal sealed record PartnerClientGeneratorView(string Generator, string Version, IReadOnlyList<PartnerClientLanguageView> Languages)
{
    public static PartnerClientGeneratorView Of(ClientGeneratorViewModel generator) =>
        new(generator.Generator, generator.Version, [.. generator.Languages.Where(language => language.Commands is not null)
            .Select(language => new PartnerClientLanguageView(language.Language, language.Packages, language.Commands!))]);
}

/// <summary>A language a partner may generate in: the packages their project adds, and the commands to copy.</summary>
internal sealed record PartnerClientLanguageView(string Language, IReadOnlyList<ClientPackage> Packages, ClientCommandsViewModel Commands);
