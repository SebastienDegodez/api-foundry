using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The JSON of the manifest of an SDK repository, <c>.foundry/manifest.json</c> (EP-007): the API, the language, the version of
/// the contract and of Kiota, the initialisation, and who owns each path; once regenerated, the repository and the commit of the
/// contract too (<c>source</c>). It holds no secret.
/// </summary>
internal static class SdkManifestJson
{
    public const string Path = ".foundry/manifest.json";

    private const string Contract = "contract";
    private const string Generator = "generator";
    private const string Version = "version";
    private const string Files = "files";
    private const string File = "path";
    private const string Owner = "owner";
    private const string Generated = "generated";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>The manifest of an initialisation.</summary>
    public static string Of(SdkInitialisationId id, SdkInitialisation initialisation)
    {
        var build = initialisation.Manifest.Build;
        var files = initialisation.Manifest.Entries(initialisation.Project).Select(entry => (JsonNode)new JsonObject
        {
            [File] = entry.Path,
            [Owner] = entry.Ownership == SdkOwnership.Generated ? Generated : "createdOnce",
        });
        return Text(new JsonObject
        {
            ["api"] = build.Contract.Name.Value,
            ["language"] = initialisation.Repository.Target.Language.Value,
            [Contract] = build.Contract.Version.Value,
            [Generator] = new JsonObject { ["name"] = PinnedGenerator.Name, [Version] = build.Generator.Value },
            ["initialisation"] = id.Text,
            [Files] = new JsonArray([.. files]),
        });
    }

    /// <summary>
    /// The same manifest once the code is generated from this contract by this Kiota: both versions, the source, and the contract
    /// of the repository, which the generation writes with the code; every other field as it is.
    /// </summary>
    public static string Regenerated(string manifest, SdkRegenerationPlanViewModel plan)
    {
        var json = JsonNode.Parse(manifest)!.AsObject();
        json[Contract] = plan.Source.Version;
        json[Generator]!.AsObject()[Version] = plan.GeneratorVersion;
        json["source"] = new JsonObject { ["repository"] = plan.Source.Repository, ["commit"] = plan.Source.Commit };
        var contract = SdkProject.Of(new ApiName(plan.Source.Api)).Contract;
        foreach (var entry in (json[Files] as JsonArray ?? []).OfType<JsonObject>().Where(entry => TextOf(entry[File]) == contract))
        {
            entry[Owner] = Generated;
        }

        return Text(json);
    }

    /// <summary>The version of the contract a manifest names; none for a text that is not one.</summary>
    public static ApiVersion? ContractOf(string manifest) => TextOf(Parsed(manifest)?[Contract]) is { Length: > 0 } version ? new ApiVersion(version) : null;

    /// <summary>What a manifest says the code is, and the language of the SDK; none for a text that is not the manifest of an SDK.</summary>
    public static (SdkBuild Held, ClientLanguage Language)? HeldOf(string manifest)
    {
        var json = Parsed(manifest);
        return (TextOf(json?["api"]), TextOf(json?["language"]), TextOf(json?[Contract]), TextOf((json?[Generator] as JsonObject)?[Version])) is
            ({ Length: > 0 } api, { Length: > 0 } language, { Length: > 0 } contract, { Length: > 0 } generator)
            ? (new SdkBuild(ApiIdentity.Of(api, contract), GeneratorVersion.Of(generator)), ClientLanguage.OfSdk(language))
            : null;
    }

    /// <summary>The JSON object of this text; none for any other text.</summary>
    internal static JsonObject? Parsed(string text)
    {
        try
        {
            var json = JsonNode.Parse(text) as JsonObject;
            // A name written twice is refused when the object is first read.
            _ = json?.Count;
            return json;
        }
        catch (Exception unreadable) when (unreadable is JsonException or ArgumentException)
        {
            return null;
        }
    }

    internal static string? TextOf(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static string Text(JsonObject json) => json.ToJsonString(Indented) + "\n";
}
