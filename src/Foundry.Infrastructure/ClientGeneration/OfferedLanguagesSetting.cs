using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The languages the instance offers its typed clients in (FR-410): <c>foundry.clients.languages</c>
/// (<c>FOUNDRY_CLIENTS_LANGUAGES</c>), their names separated by commas, in the order the portal shows them
/// (<c>csharp, typescript</c>); every language unless set. The composition root reads it at the start: a language Foundry
/// does not deliver, or a list that names none, stops it (<see cref="InvalidOperationException"/>), naming what is wrong and
/// what is possible.
/// </summary>
internal static class OfferedLanguagesSetting
{
    internal const string Languages = "foundry.clients.languages";

    internal static OfferedLanguages Of(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, Languages) is not { } written)
        {
            return OfferedLanguages.All;
        }

        try
        {
            return OfferedLanguages.Of(written.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
        catch (ClientLanguageNotAvailableException unknown)
        {
            throw new InvalidOperationException($"{Languages}: {unknown.Language} is no language Foundry writes a client in. {Possible}", unknown);
        }
        catch (NoLanguageOfferedException none)
        {
            throw new InvalidOperationException($"{Languages} names no language: leave it out to offer them all. {Possible}", none);
        }
    }

    private static string Possible => "Possible languages: " + string.Join(", ", ClientLanguage.Delivered.Select(language => language.Value));
}
