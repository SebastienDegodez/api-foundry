using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IPinnedClientGenerator"/>: Kiota at the version the configuration of Foundry's tools pins
/// (<c>.config/dotnet-tools.json</c>, tool <c>microsoft.openapi.kiota</c>, embedded at build), and the maturity and the packages
/// of the client of each language as <c>kiota info -l &lt;language&gt; --json</c> wrote them at that version, without any contract
/// (<c>Resources/kiota/&lt;language&gt;.json</c>, embedded too). A test runs the pinned Kiota again and compares, so that a new version brings its own list.
/// </summary>
internal sealed class PinnedKiota : IPinnedClientGenerator
{
    private const string Tool = "microsoft.openapi.kiota";

    public PinnedGenerator Generator()
    {
        using var tools = Read("kiota/dotnet-tools.json");
        return new PinnedGenerator(GeneratorVersion.Of(tools.RootElement.GetProperty("tools").GetProperty(Tool).GetProperty("version").GetString()!));
    }

    public IReadOnlyList<ClientPackage> PackagesOf(ClientLanguage language)
    {
        using var info = InfoOf(language);
        return [.. info.RootElement.GetProperty("dependencies").EnumerateArray().Select(dependency =>
            new ClientPackage(dependency.GetProperty("name").GetString()!, dependency.GetProperty("version").GetString()!))];
    }

    public ClientMaturity MaturityOf(ClientLanguage language)
    {
        using var info = InfoOf(language);
        return Enum.Parse<ClientMaturity>(info.RootElement.GetProperty("maturityLevel").GetString()!);
    }

    private static JsonDocument InfoOf(ClientLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return Read("kiota/" + language.Value + ".json");
    }

    private static JsonDocument Read(string resource)
    {
        using var stream = typeof(PinnedKiota).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Missing resource " + resource);
        return JsonDocument.Parse(stream);
    }
}
