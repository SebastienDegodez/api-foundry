using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The JSON line of one SDK repository given to Foundry (EP-007), the same in the file of the instance and in its database:
/// its identifier, its API, its language as Kiota names it, its forge and its repository, then who gave it and when. A line that cannot be read is
/// skipped and reported.
/// </summary>
internal static class SdkRepositoryLines
{
    internal static string LineOf(SdkRepositoryId id, SdkRepository repository) =>
        JsonSerializer.Serialize(new SdkRepositoryLine(id.Text, repository.Target.Api.Value, repository.Target.Language.Value,
            repository.Repository.Forge.Identifier, repository.Repository.Value)
        {
            Person = repository.Gift?.Person,
            At = repository.Gift is { } gift ? StoreFiles.InstantText(gift.At) : null,
        }, SdkRepositoryLineJson.Default.SdkRepositoryLine);

    /// <summary>The repositories of these lines, in their order, a line that cannot be read skipped, reported to <paramref name="skipped"/> and told by them (<see cref="SdkRepositories.ReadWhole"/>).</summary>
    internal static SdkRepositories RepositoriesOf(IEnumerable<string> lines, Action<string> skipped)
    {
        List<SdkRepository?> read = [.. lines.Select(line => Read(line, skipped))];
        var repositories = new SdkRepositories(read.OfType<SdkRepository>());
        return read.Contains(null) ? repositories.ReadInPart() : repositories;
    }

    private static SdkRepository? Read(string line, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(line, SdkRepositoryLineJson.Default.SdkRepositoryLine) is { Id: not null, Api: not null, Language: not null, Forge: not null, Repository: not null } read
                ? new SdkRepository(new SdkTarget(new ApiName(read.Api), ClientLanguage.OfSdk(read.Language)), new RepositoryName(Forge.Named(read.Forge), read.Repository))
                    .GivenBy(GiftOf(read))
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException or RepositoryLocationInvalidException or ClientLanguageNotAvailableException)
        {
            return Skipped(skipped);
        }
    }

    /// <summary>Who gave it and when; none in a line written before they were kept.</summary>
    private static SdkGift? GiftOf(SdkRepositoryLine read) => read is { Person: { } person, At: { } at } ? new SdkGift(person, StoreFiles.Instant(at)) : null;

    private static SdkRepository? Skipped(Action<string> skipped)
    {
        skipped("an SDK repository that cannot be read");
        return null;
    }
}

/// <summary>One SDK repository as a line. Additions only.</summary>
internal sealed record SdkRepositoryLine(string Id, string Api, string Language, string Forge, string Repository)
{
    /// <summary>Who gave it and when; none in a line written before they were kept.</summary>
    public string? Person { get; init; }

    public string? At { get; init; }
}

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SdkRepositoryLine))]
internal sealed partial class SdkRepositoryLineJson : JsonSerializerContext;
