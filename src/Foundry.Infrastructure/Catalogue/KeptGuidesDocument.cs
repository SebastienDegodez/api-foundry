using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The JSON document of the guides of an API, the same in a file and in a row of a database: each guide with the identity of its file in git,
/// its text and the date of its last change, what was left out, and the other APIs of the folder (none in a document written before they were kept, until the next pass).
/// </summary>
internal sealed record KeptGuidesDocument(List<StoredGuide> Guides, List<StoredGuideFile> TooLong, int TooMany, List<string>? SharedWith = null)
{
    internal static string TextOf(FolderGuides kept) => JsonSerializer.Serialize(
        new KeptGuidesDocument(
            [.. kept.Guides.Guides.Select(StoredGuide.Of)],
            [.. kept.Guides.LeftOut.TooLong.Select(StoredGuideFile.Of)],
            kept.Guides.LeftOut.TooMany,
            [.. kept.SharedWith.Select(api => api.Value)]),
        KeptGuidesJson.Default.KeptGuidesDocument);

    /// <summary>The guides a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass reads them in the repository again.</summary>
    internal static FolderGuides? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptGuidesJson.Default.KeptGuidesDocument)?.Kept(), skipped, "Ignored the unreadable guides of an API: ");

    private FolderGuides Kept() => new(
        new ApiGuides([.. Guides.Select(guide => guide.Guide())], new GuidesLeftOut([.. TooLong.Select(file => file.File())], TooMany)),
        [.. (SharedWith ?? []).Select(name => new ApiName(name))]);
}

/// <summary>The file of a guide: its name, its identity in git and its size, when the forge told one.</summary>
internal sealed record StoredGuideFile(string Name, string Blob, long? Size)
{
    internal static StoredGuideFile Of(GuideFile file) => new(file.Name, file.Content.Id.Value, file.Content.Size);

    internal GuideFile File() => new(Name, new GuideContent(new BlobId(Blob), Size));
}

/// <summary>A guide: its file, its text as written, and its last change in ISO-8601, UTC; none when the forge told none.</summary>
internal sealed record StoredGuide(StoredGuideFile File, string Text, string? ChangedAt)
{
    internal static StoredGuide Of(ApiGuide guide) =>
        new(StoredGuideFile.Of(guide.File), guide.Text.Written, guide.Text.ChangedAt is { } changed ? StoreFiles.InstantText(changed) : null);

    internal ApiGuide Guide() => new(File.File(), new GuideText(Text, ChangedAt is null ? null : StoreFiles.Instant(ChangedAt)));
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeptGuidesDocument))]
internal sealed partial class KeptGuidesJson : JsonSerializerContext;
