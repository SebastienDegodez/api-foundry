using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>The scoring to do of each API, one document per API (<see cref="ScoringTaskDocument"/>).</summary>
internal sealed class ScoringTaskStore(IApiDocuments documents, Action<string>? skipped = null) : IScoringTaskRepository
{
    /// <summary>The folder of the documents, and their table.</summary>
    internal const string Folder = "scoring-tasks", Table = "scoring_tasks";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(ScoringTask task, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);
        await documents.WriteAsync(task.Text.Api.Name, ScoringTaskDocument.TextOf(task), cancellationToken);
    }

    public async Task<ScoringTask?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await documents.OfAsync(api, cancellationToken) is { } document ? ScoringTaskDocument.Read(document, skipped) : null;

    public async Task<IReadOnlyList<ScoringTask>> AmongAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        [.. (await documents.AmongAsync(apis, reason => skipped("Ignored the scoring of a contract: " + reason), cancellationToken)).Values
            .Select(document => ScoringTaskDocument.Read(document, skipped)).OfType<ScoringTask>()];
}

/// <summary>
/// The JSON document of the scoring of an API, the same in a file and in a row of a database: the API, the version and the print of
/// its contract, the state of the card of its agent, the grid, the state, how many attempts were made, and when the next one may start, in ISO-8601, UTC.
/// </summary>
internal sealed record ScoringTaskDocument(string Api, string Version, string Print, int Grid, ScoringState State, int Attempts, string NextAt, AgentCardStanding Card = AgentCardStanding.None)
{
    internal static string TextOf(ScoringTask task) => JsonSerializer.Serialize(
        new ScoringTaskDocument(task.Text.Api.Name.Value, task.Text.Api.Version.Value, task.Text.Print, task.Subject.GridVersion, task.Progress.State, task.Progress.Attempts.Made, StoreFiles.InstantText(task.Progress.Attempts.NextAt), task.Text.Card),
        ScoringTaskJson.Default.ScoringTaskDocument);

    /// <summary>The task a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass writes it again.</summary>
    internal static ScoringTask? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, ScoringTaskJson.Default.ScoringTaskDocument)?.Task(), skipped, "Ignored the unreadable scoring of a contract: ");

    private ScoringTask Task() => new(
        new ScoringSubject(new ScoredText(ApiIdentity.Of(Api, Version), new ScoredFiles(Print, Card)), Grid), new ScoringProgress(State, new ScoringAttempts(Attempts, StoreFiles.Instant(NextAt))));
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(ScoringTaskDocument))]
internal sealed partial class ScoringTaskJson : JsonSerializerContext;
