using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// One proposal as its file holds it (EP-008-S06): what its <see cref="IProposalRecording"/> told, in plain fields, and when
/// it was first saved. Never the domain objects themselves, so that a domain refactoring does not change the files.
/// Evolution rule: additions only (an unknown field is ignored on reading, a missing list is empty).
/// </summary>
internal sealed record StoredProposal(string Id, string TeamSpace, string SubmittedAt, StoredDelivery Delivery,
    StoredText? Edited = null, StoredApproved? Approved = null, List<StoredItem>? Items = null,
    List<StoredNote>? Notes = null, List<StoredNotice>? Notices = null)
{
    /// <summary>Tells a proposal to a recorder and returns what it kept, first saved at <paramref name="submittedAt"/>.</summary>
    internal static StoredProposal Of(Domain.Proposal.Proposal proposal, DateTimeOffset submittedAt)
    {
        var recorder = new Recorder();
        proposal.RecordTo(recorder);
        return recorder.Stored(submittedAt);
    }

    internal DateTimeOffset Submitted() =>
        DateTimeOffset.Parse(SubmittedAt, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind);

    /// <summary>The proposal, rebuilt through the domain's recall; an invalid field is refused as the domain refuses it.</summary>
    internal Domain.Proposal.Proposal Proposal()
    {
        var recall = new ProposalRecall();
        recall.Identity(new ProposalId(Id), new TeamSpaceId(TeamSpace));
        recall.Delivery(Delivery.Delivered());
        if (Edited is not null)
        {
            recall.Edited(Edited.Text());
        }

        if (Approved is not null)
        {
            recall.Approved(Approved.Delivered());
        }

        foreach (var item in Items ?? [])
        {
            recall.Item(item.Key(), item.Origin.Provenance(), Named<Severity>(item.Severity), Named<Decision>(item.Decision));
        }

        recall.Notes([.. (Notes ?? []).Select(note => note.Note())]);
        recall.Notices([.. (Notices ?? []).Select(notice => notice.Notice())]);
        return recall.Proposal();
    }

    internal static TEnum Named<TEnum>(string name) where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(name, out var value) && Enum.IsDefined(value)
            ? value
            : throw new FormatException("Unknown " + typeof(TEnum).Name + ": " + name);

    private sealed class Recorder : IProposalRecording
    {
        private readonly List<StoredItem> items = [];
        private ProposalId? id;
        private TeamSpaceId? teamSpace;
        private StoredDelivery? delivery;
        private StoredText? edited;
        private StoredApproved? approved;
        private List<StoredNote> notes = [];
        private List<StoredNotice> notices = [];

        public void Identity(ProposalId proposalId, TeamSpaceId teamSpaceId)
        {
            id = proposalId;
            teamSpace = teamSpaceId;
        }

        public void Delivery(ProposedDelivery proposed) => delivery = StoredDelivery.Of(proposed);

        public void Edited(PullRequestText text) => edited = StoredText.Of(text);

        public void Approved(DeliveryContent content) =>
            approved = new StoredApproved(StoredContent.Of(content.Content), StoredText.Of(content.Description));

        public void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision) =>
            items.Add(new StoredItem(key.Operation.Value, key.ItemName.Value, StoredOrigin.Of(provenance),
                severity.ToString(), decision.ToString()));

        public void Notes(IReadOnlyList<ProposalNote> told) =>
            notes = [.. told.Select(note => new StoredNote(note.Reason, [.. note.Parameters]))];

        public void Notices(IReadOnlyList<Notice> told) =>
            notices = [.. told.Select(notice => new StoredNotice(notice.Operation.Value, notice.Reason))];

        internal StoredProposal Stored(DateTimeOffset submittedAt) =>
            new(id!.Value, teamSpace!.Value, submittedAt.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                delivery!, edited, approved, [.. items], notes, notices);
    }
}

internal sealed record StoredDelivery(StoredContent Content, StoredContract? Contract = null)
{
    internal static StoredDelivery Of(ProposedDelivery proposed) =>
        new(StoredContent.Of(proposed.Proposed), proposed.Contract is { } contract ? StoredContract.Of(contract) : null);

    internal ProposedDelivery Delivered() => new(Content.Content(), Contract?.Contract());
}

internal sealed record StoredContract(string Path, string Content)
{
    internal static StoredContract Of(SourceContract contract) => new(contract.Path.Value, contract.Content.Value);

    internal SourceContract Contract() => new(Path, Content);
}

internal sealed record StoredContent(string Api, string Version, string FileStem, List<StoredFile>? Files = null, List<StoredGap>? Gaps = null)
{
    internal static StoredContent Of(ProposedContent content) =>
        new(content.Subject.Api.Name.Value, content.Subject.Api.Version.Value, content.Subject.FileStem.Value,
            [.. content.Files().Select(file => new StoredFile(file.Path, file.Content))],
            [.. content.Report().Gaps.Select(StoredGap.Of)]);

    internal ProposedContent Content() =>
        new(new ProposalSubject(ApiIdentity.Of(Api, Version), new FileStem(FileStem)),
            new ProposedFiles((Files ?? []).Select(file => new ProposedFile(file.Path, file.Content))),
            new CoverageReport([.. (Gaps ?? []).Select(gap => gap.Gap())]));
}

internal sealed record StoredFile(string Path, string Content);

internal sealed record StoredGap(string Operation, string Field, StoredOrigin Provenance, string Reason)
{
    internal static StoredGap Of(CoverageGap gap) =>
        new(gap.Location.Operation.Value, gap.Location.Field, StoredOrigin.Of(gap.Cause.Provenance), gap.Cause.Reason);

    internal CoverageGap Gap() => new(new OperationKey(Operation), Field, Provenance.Provenance(), Reason);
}

internal sealed record StoredText(string Title, string Body)
{
    internal static StoredText Of(PullRequestText text) => new(text.Title.Value, text.Body.Value);

    internal PullRequestText Text() => new(Title, Body);
}

internal sealed record StoredApproved(StoredContent Content, StoredText Description)
{
    internal DeliveryContent Delivered() => new(Content.Content(), Description.Text());
}

internal sealed record StoredItem(string Operation, string Name, StoredOrigin Origin, string Severity, string Decision)
{
    internal ReviewItemKey Key() => new(new OperationKey(Operation), new ItemName(Name));
}

internal sealed record StoredOrigin(string Technique, StoredAlgorithm? Algorithm = null,
    List<StoredValue>? Values = null, List<StoredValueNote>? Notes = null, StoredScenario? Scenario = null, int? Calls = null)
{
    internal static StoredOrigin Of(Provenance provenance) =>
        new(provenance.Technique(),
            provenance.Algorithm() is { } algorithm ? new StoredAlgorithm(algorithm.Id, algorithm.Version) : null,
            [.. provenance.Values().Select(value => new StoredValue(value.Path, value.Sourced.Value, value.Sourced.Origin))],
            [.. provenance.Notes().Select(note => new StoredValueNote(note.Path, note.Reason))],
            provenance.Scenario() is { } scenario ? new StoredScenario(scenario.Reference, scenario.Link) : null,
            provenance.RepresentedCalls()?.Count);

    internal Provenance Provenance() =>
        new(Technique, Algorithm is { } algorithm ? new AlgorithmReference(algorithm.Id, algorithm.Version) : null,
            new ItemValues([.. (Values ?? []).Select(value => new ValueProvenance(value.Path, value.Value, value.Origin))],
                [.. (Notes ?? []).Select(note => new ItemNote(note.Path, note.Reason))]),
            new TraceSource(Scenario is { } scenario ? new ScenarioProvenance(scenario.Reference, scenario.Link) : null,
                Calls is { } calls ? new RepresentedCalls(calls) : null));
}

internal sealed record StoredAlgorithm(string Id, int Version);

internal sealed record StoredValue(string Path, string Value, string Origin);

internal sealed record StoredValueNote(string Path, string Reason);

internal sealed record StoredScenario(string Reference, string Link);

internal sealed record StoredNote(string Reason, List<string>? Parameters = null)
{
    internal ProposalNote Note() => new(Reason, [.. Parameters ?? []]);
}

internal sealed record StoredNotice(string Operation, string Reason)
{
    internal Notice Notice() => new(new OperationKey(Operation), Reason);
}

/// <summary>The JSON of a proposal file, generated at build time (Native AOT, no reflection): camel-case names, nulls left out. The names are this store's own. The store builds its instance with the text unescaped; these options are the ones its metadata is generated from.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredProposal))]
internal sealed partial class StoredProposalJson : JsonSerializerContext
{
    /// <summary>
    /// The text as it is (no \uXXXX for accents): a document stays about the size of its text, so the limit of reading and
    /// the limit of writing agree. The names and omissions come from the generated context's own options.
    /// </summary>
    public static StoredProposalJson Documents { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    });
}
