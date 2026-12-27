using Foundry.Application.Shared;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The delivered examples journal of each team space, kept on disk beside the decision journal so that it survives a
/// restart and outlives the proposals (FR-104, PRD §11 Audit): one JSON object per line in
/// <c>&lt;directory&gt;/&lt;team space&gt;/delivered-examples.jsonl</c>, appended, never rewritten, under an exclusive lock
/// for an append and a shared one for a read (<see cref="JsonLinesJournal"/>). A line is an opening (<c>"line": "opened"</c>)
/// or a settlement (<c>"line": "settled"</c>); a settlement is appended only when the journal holds none of the same address,
/// read and written under the same lock, so that two replicas never keep two. A line it cannot read (torn, or written by a
/// later version) is skipped, reported to <c>skipped</c> and told by the deliveries read (<see cref="ExampleDeliveries.ReadWhole"/>); unknown fields are ignored. No line holds a value of an example
/// (NFR-02). A team space reads only its own file (§11 Isolation).
/// </summary>
internal sealed class FileDeliveredExamplesJournal : IDeliveredExamplesJournalGateway
{
    private const string FileName = "delivered-examples.jsonl";

    private readonly string directory;
    private readonly JsonLinesJournal journal;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a line or a folder was skipped; a warning on the standard error by default.</param>
    public FileDeliveredExamplesJournal(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        journal = new JsonLinesJournal(directory, FileName);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(opened);
        await journal.AppendAsync(teamSpaceId, OpenedBytes(opened), cancellationToken);
    }

    public async ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(settled);
        return await journal.AppendAsync(teamSpaceId, SettledBytes(settled), lines => HoldsNone(teamSpaceId, lines, settled), cancellationToken);
    }

    public async ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return await journal.ReadAsync(teamSpaceId, lines => Deliveries(teamSpaceId, lines), cancellationToken);
    }

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(directory) || StoreFiles.IsLink(directory))
        {
            return ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
        }

        return ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([.. Directory.EnumerateDirectories(directory).Order(StringComparer.Ordinal)
            .Where(team => !StoreFiles.IsLink(team) && File.Exists(Path.Combine(team, FileName)))
            .Select(TeamSpaceOf).OfType<TeamSpaceId>()]);
    }

    private static byte[] OpenedBytes(ExamplePullRequestOpened opened) =>
        JsonSerializer.SerializeToUtf8Bytes(OpenedLine.Of(opened), DeliveredExampleLineJson.Default.DeliveredExampleLine);

    private static byte[] SettledBytes(PullRequestSettled settled) =>
        JsonSerializer.SerializeToUtf8Bytes(SettledLine.Of(settled), DeliveredExampleLineJson.Default.DeliveredExampleLine);

    /// <summary>Whether none of the lines is a settlement of the same address as <paramref name="settled"/>.</summary>
    private bool HoldsNone(TeamSpaceId teamSpaceId, IEnumerable<string> lines, PullRequestSettled settled) =>
        !lines.Select(line => Read(teamSpaceId, line)).OfType<PullRequestSettled>().Any(other => other.Address == settled.Address);

    /// <summary>The openings and the settlements of the lines, those it cannot read left out, which the deliveries tell.</summary>
    private ExampleDeliveries Deliveries(TeamSpaceId teamSpaceId, IEnumerable<string> lines) =>
        DeliveredExampleLine.Deliveries(lines.Select(line => Read(teamSpaceId, line)));

    private TeamSpaceId? TeamSpaceOf(string team)
    {
        var name = Path.GetFileName(team);
        if (TeamSpaceId.IsTeamSpace(name))
        {
            return new TeamSpaceId(name);
        }

        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
        skipped(Printable.Of($"Skipped {team}, which names no team space"));
        return null;
    }

    /// <summary>The opening or the settlement a line keeps, or null when it cannot be read.</summary>
    private object? Read(TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            return DeliveredExampleLine.Read(line);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract (Sebastien, 2026-12-06)
            skipped(Printable.Of($"Skipped an unreadable line of the delivered examples journal {journal.FileOf(teamSpaceId)}: {unreadable.Message}"));
            return null;
        }
    }
}

/// <summary>A line of the journal: an opening or a settlement. Additions only.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "line")]
[JsonDerivedType(typeof(OpenedLine), "opened")]
[JsonDerivedType(typeof(SettledLine), "settled")]
internal abstract record DeliveredExampleLine
{
    /// <summary>The line of an opening, as a row of a database keeps it: typed, as Dapper.AOT does not see the JSON source generator's types.</summary>
    internal static string TextOf(ExamplePullRequestOpened opened) =>
        JsonSerializer.Serialize(OpenedLine.Of(opened), DeliveredExampleLineJson.Default.DeliveredExampleLine);

    /// <summary>The line of a settlement, as a row of a database keeps it.</summary>
    internal static string TextOf(PullRequestSettled settled) =>
        JsonSerializer.Serialize(SettledLine.Of(settled), DeliveredExampleLineJson.Default.DeliveredExampleLine);

    /// <summary>The openings and the settlements of the lines read, in their order; read in part when one of them is none, a line that could not be read.</summary>
    internal static ExampleDeliveries Deliveries(IEnumerable<object?> read)
    {
        List<object?> lines = [.. read];
        var deliveries = new ExampleDeliveries(lines.OfType<ExamplePullRequestOpened>(), lines.OfType<PullRequestSettled>());
        return lines.Contains(null) ? deliveries.ReadInPart() : deliveries;
    }

    /// <summary>The opening or the settlement this line keeps; it throws when the line cannot be read.</summary>
    internal static object? Read(string line) => JsonSerializer.Deserialize(line, DeliveredExampleLineJson.Default.DeliveredExampleLine) switch
    {
        OpenedLine opened => opened.Opened(),
        SettledLine settled => settled.Settled(),
        _ => null,
    };
}

/// <summary>
/// The opening of a pull request for one example: which example of which API, its technique, the kinds of origin of its
/// values, who reviewed it (<c>team rule</c> when no person did), when, and where the pull request lives; then, absent from a
/// line written before they were kept (EP-001-S07), when the person accepted it and the status of its response.
/// </summary>
internal sealed record OpenedLine(
    string Api,
    string Version,
    string Operation,
    string Example,
    string Technique,
    IReadOnlyList<string> Origins,
    string Reviewer,
    string OpenedAt,
    string Address,
    string Forge,
    string Repository,
    string Base,
    string Head,
    string Number,
    string Commit,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReviewedAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Status = null) : DeliveredExampleLine
{
    internal static OpenedLine Of(ExamplePullRequestOpened opened)
    {
        var (subject, review) = (opened.Example.Subject, opened.Example.Review);
        var location = opened.Opening.PullRequest;
        var @base = location.Branches.Base;
        return new OpenedLine(subject.Api.Name.Value, subject.Api.Version.Value, subject.Key.Operation.Value, subject.Key.ItemName.Value,
            review.Production.Technique, [.. review.Production.Origins.Kinds.Select(kind => kind.Text())], review.Reviewer.Name,
            StoreFiles.InstantText(opened.Opening.OpenedAt), location.Address().OriginalString, @base.Repository.Forge.Identifier,
            @base.Repository.Value, @base.Branch.Value, location.Branches.Head.Value, location.Pin().Number, location.Pin().Head.Value,
            review.Acceptance.At is { } reviewedAt ? StoreFiles.InstantText(reviewedAt) : null, review.Production.Status);
    }

    internal ExamplePullRequestOpened Opened() => new(
        new DeliveredExample(
            new ExampleSubject(ApiIdentity.Of(Api, Version), new ReviewItemKey(new OperationKey(Operation), new ItemName(Example))),
            new ExampleReview(
                new ExampleProduction(new ExampleDesign(Technique, Status), new ValueOrigins(Origins.Select(KindOf).ToValueList())),
                new ExampleAcceptance(new Reviewer(Reviewer), ReviewedAt is { } reviewedAt ? StoreFiles.Instant(reviewedAt) : null))),
        new PullRequestOpening(
            new PullRequestLocation(
                new PullRequestBranches(RepositoryBranch.Of(Domain.SharedKernel.Forge.Named(Forge), Repository, Base), new BranchName(Head)),
                new Uri(Address), new PullRequestPin(Number, new MergeCommit(Commit))),
            StoreFiles.Instant(OpenedAt)));

    /// <summary>The kind of this code; a code of a later version reads as unknown.</summary>
    private static OriginKind KindOf(string code) =>
        Enum.GetValues<OriginKind>().Where(kind => kind.Text() == code).DefaultIfEmpty(OriginKind.Unknown).First();
}

/// <summary>How a pull request settled: <c>merged</c> or <c>closed</c>, and when.</summary>
internal sealed record SettledLine(string Address, string State, string SettledAt) : DeliveredExampleLine
{
    internal static SettledLine Of(PullRequestSettled settled) =>
        new(settled.Address.Value, settled.Settlement.State.Text(), StoreFiles.InstantText(settled.Settlement.SettledAt));

    internal PullRequestSettled Settled() =>
        new(new PullRequestAddress(Address), new PullRequestSettlement(PullRequestStates.WithText(State), StoreFiles.Instant(SettledAt)));
}

/// <summary>The JSON of a journal line, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(DeliveredExampleLine))]
internal sealed partial class DeliveredExampleLineJson : JsonSerializerContext;
