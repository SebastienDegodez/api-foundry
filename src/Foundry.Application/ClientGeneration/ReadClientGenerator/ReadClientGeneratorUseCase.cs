using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ReadClientGeneratorQuery"/> (FR-411, EP-004-S02 AC-05): Kiota, the version Foundry pins, and the
/// packages of the .NET client as Kiota lists them at that version, the same for every API of the catalogue.
/// </summary>
public sealed class ReadClientGeneratorUseCase(IPinnedClientGenerator pinned)
{
    public const string Generator = "Kiota";

    public ClientGeneratorViewModel Handle(ReadClientGeneratorQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return new ClientGeneratorViewModel(
            Generator,
            pinned.Generator().Version.Value,
            [new ClientLanguageViewModel(ClientLanguage.CSharp.Value, pinned.PackagesOf(ClientLanguage.CSharp))]);
    }
}
