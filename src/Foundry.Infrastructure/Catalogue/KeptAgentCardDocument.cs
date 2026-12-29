using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The JSON document of the card of the agent of an API, the same in a file and in a row of a database: the card published, its text as the team
/// wrote it, the file refused since with what to correct in it, and the other APIs of the folder (none in a document written before they were kept, until the next pass).
/// </summary>
internal sealed record KeptAgentCardDocument(StoredAgentCard? Published, StoredRefusedCard? Refused, List<string>? SharedWith = null)
{
    internal static string TextOf(FolderAgentCard kept) => JsonSerializer.Serialize(
        new KeptAgentCardDocument(
            kept.Card.Published is { } published ? StoredAgentCard.Of(published) : null,
            kept.Card.Refused is { } refused ? new StoredRefusedCard(StoredRepositoryFile.Of(refused.File), [.. refused.Faults]) : null,
            [.. kept.SharedWith.Select(api => api.Value)]),
        KeptAgentCardJson.Default.KeptAgentCardDocument);

    /// <summary>The card a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass reads it in the repository again.</summary>
    internal static FolderAgentCard? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptAgentCardJson.Default.KeptAgentCardDocument)?.Kept(), skipped, "Ignored the unreadable agent card of an API: ");

    private FolderAgentCard Kept() => new(
        new KeptAgentCard(Published?.Card(), Refused is null ? null : new RefusedAgentCard(Refused.File.File(), [.. Refused.Faults])),
        [.. (SharedWith ?? []).Select(name => new ApiName(name))]);
}

/// <summary>The card published: its file, its text as written, and its last change in ISO-8601, UTC; none when the forge told none.</summary>
internal sealed record StoredAgentCard(StoredRepositoryFile File, string Text, string? ChangedAt)
{
    internal static StoredAgentCard Of(PublishedAgentCard card) =>
        new(StoredRepositoryFile.Of(card.File), card.Text.Written, card.Text.ChangedAt is { } changed ? StoreFiles.InstantText(changed) : null);

    internal PublishedAgentCard Card() => new(File.File(), new RepositoryText(Text, ChangedAt is null ? null : StoreFiles.Instant(ChangedAt)));
}

/// <summary>The file refused, and each place to correct with what is expected there.</summary>
internal sealed record StoredRefusedCard(StoredRepositoryFile File, List<CardFault> Faults);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(KeptAgentCardDocument))]
internal sealed partial class KeptAgentCardJson : JsonSerializerContext;
