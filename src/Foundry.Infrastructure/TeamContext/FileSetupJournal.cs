using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.FirstLaunch;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The audit of first launches (E5.6, PRD §11 Audit), beside the decision journal: one JSON object per line in
/// <c>&lt;directory&gt;/&lt;team space&gt;/setups.jsonl</c>, appended under an exclusive file lock, never rewritten
/// (<see cref="JsonLinesJournal"/>): when (<c>setAt</c>, the <see cref="TimeProvider"/>), who (<c>author</c>) and what
/// (repository, contract files, delivery, Microcks address or <c>skipped</c>). A team space writes only its own file,
/// never through a link (§11 Isolation). A line that cannot be appended is an error: the first launch stops before its
/// choices are written.
/// </summary>
public sealed class FileSetupJournal : ISetupJournalGateway
{
    private const string FileName = "setups.jsonl";

    private readonly JsonLinesJournal journal;
    private readonly TimeProvider time;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="time">The clock each first launch is stamped with.</param>
    public FileSetupJournal(string directory, TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        journal = new JsonLinesJournal(directory, FileName);
        this.time = time ?? TimeProvider.System;
    }

    public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        journal.Append(teamSpaceId, LineOf(author, setup));
    }

    /// <summary>The async twin of <see cref="Record"/>: the same line, appended under the journal's lock without blocking.</summary>
    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await journal.AppendAsync(teamSpaceId, LineOf(author, setup), cancellationToken);
    }

    private byte[] LineOf(SetupAuthor author, TeamSetup setup)
    {
        ArgumentNullException.ThrowIfNull(author);
        ArgumentNullException.ThrowIfNull(setup);
        return JsonSerializer.SerializeToUtf8Bytes(SetupLine.Of(time.GetUtcNow(), author, setup), SetupLineJson.Default.SetupLine);
    }
}

/// <summary>One first launch as a line of the journal file. Additions only.</summary>
internal sealed record SetupLine(string SetAt, string Author, string Repository, string ContractFiles, string Delivery, string Microcks)
{
    private const string Skipped = "skipped";

    internal static SetupLine Of(DateTimeOffset at, SetupAuthor author, TeamSetup setup) => new(
        StoreFiles.InstantText(at),
        author.Name,
        setup.Contracts.Repository.Value,
        setup.Contracts.Files.Value,
        setup.Delivery.Channel.Identifier,
        setup.Delivery.Microcks?.Address.OriginalString ?? Skipped);
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SetupLine))]
internal sealed partial class SetupLineJson : JsonSerializerContext;
