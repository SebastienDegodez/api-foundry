using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The JSON document of the guides of an API, the same in a file and in a row of a database: each guide with the identity of its file in git,
/// its text and the date of its last change, what was left out, the other APIs of the folder, and the folders known (none in a document written before they were kept, until the next pass).
/// </summary>
internal sealed record KeptGuidesDocument(List<StoredGuide> Guides, List<StoredRepositoryFile> TooLong, int TooMany, List<string>? SharedWith = null, List<StoredFolder>? Folders = null)
{
    internal static string TextOf(FolderGuides kept) => JsonSerializer.Serialize(
        new KeptGuidesDocument(
            [.. kept.Guides.Guides.Select(StoredGuide.Of)],
            [.. kept.Guides.LeftOut.TooLong.Select(StoredRepositoryFile.Of)],
            kept.Guides.LeftOut.TooMany,
            [.. kept.Folder.SharedWith.Select(api => api.Value)],
            [.. kept.Folder.Known.Select(StoredFolder.Of)]),
        KeptGuidesJson.Default.KeptGuidesDocument);

    /// <summary>The guides a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass reads them in the repository again.</summary>
    internal static FolderGuides? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptGuidesJson.Default.KeptGuidesDocument)?.Kept(), skipped, "Ignored the unreadable guides of an API: ");

    private FolderGuides Kept() => new(
        new ApiGuides([.. Guides.Select(guide => guide.Guide())], new GuidesLeftOut([.. TooLong.Select(file => file.File())], TooMany)),
        new GuidesFolder([.. (Folders ?? []).Select(folder => folder.Folder())], [.. (SharedWith ?? []).Select(name => new ApiName(name))]));
}

/// <summary>A guide: its file, its text as written, and its last change in ISO-8601, UTC; none when the forge told none.</summary>
internal sealed record StoredGuide(StoredRepositoryFile File, string Text, string? ChangedAt)
{
    internal static StoredGuide Of(ApiGuide guide) =>
        new(StoredRepositoryFile.Of(guide.File), guide.Text.Written, guide.Text.ChangedAt is { } changed ? StoreFiles.InstantText(changed) : null);

    internal ApiGuide Guide() => new(File.File(), new RepositoryText(Text, ChangedAt is null ? null : StoreFiles.Instant(ChangedAt)));
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeptGuidesDocument))]
internal sealed partial class KeptGuidesJson : JsonSerializerContext;
