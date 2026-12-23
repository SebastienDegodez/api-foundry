using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// An automatic merge as every storage mode keeps it (E4.3), one JSON document each: the pull request the rule merges, since
/// when it awaits the forge, and what it came to.
/// </summary>
internal sealed record StoredAutomaticMerge(string Proposal, string TeamSpace, StoredPullRequest PullRequest, string Since, StoredMergeStatus Status)
{
    private const string Unreadable = "Skipped the unreadable automatic merge ";

    public static string TextOf(AutomaticMerge merge) =>
        JsonSerializer.Serialize(Of(merge), StoredAutomaticMergeJson.Documents.StoredAutomaticMerge);

    /// <summary>The merge of the document; none, told to <paramref name="skipped"/>, when it is not one this instance wrote.</summary>
    public static AutomaticMerge? Read(string document, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(document, StoredAutomaticMergeJson.Documents.StoredAutomaticMerge)?.Merge();
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException or RepositoryLocationInvalidException)
        {
            skipped(Printable.Of(Unreadable + unreadable.Message));
            return null;
        }
    }

    private static StoredAutomaticMerge Of(AutomaticMerge merge) => new(merge.ProposalId().Value, merge.TeamSpaceId().Value,
        StoredPullRequest.Of(merge.PullRequest()), StoreFiles.InstantText(merge.Since()), StoredMergeStatus.Of(merge.Status()));

    private AutomaticMerge Merge() =>
        AutomaticMerge.Kept(new ProposalId(Proposal), new TeamSpaceId(TeamSpace), PullRequest.Location(), StoreFiles.Instant(Since), Status.Status());
}

/// <summary>The pull request of a merge: its base, the branch Foundry created, its address, and the number and commit that pin it.</summary>
internal sealed record StoredPullRequest(string Forge, string Repository, string Base, string Branch, StoredPin Pin)
{
    internal static StoredPullRequest Of(PullRequestLocation location) => new(location.Branches.Base.Repository.Forge.Identifier,
        location.Branches.Base.Repository.Value, location.Branches.Base.Branch.Value, location.Branches.Head.Value,
        new StoredPin(location.Address().OriginalString, location.Pin().Number, location.Pin().Head.Value));

    internal PullRequestLocation Location() => new(
        new PullRequestBranches(RepositoryBranch.Of(Domain.SharedKernel.Forge.Named(Forge), Repository, Base), new BranchName(Branch)),
        new Uri(Pin.Address), new PullRequestPin(Pin.Number, new MergeCommit(Pin.Head)));
}

internal sealed record StoredPin(string Address, string Number, string Head);

internal sealed record StoredMergeStatus(string State, string Words, string? Cause = null)
{
    internal static StoredMergeStatus Of(MergeStatus status) =>
        new(status.State.ToString(), status.Outcome.Words, status.Outcome.Cause?.ToString());

    internal MergeStatus Status() =>
        new(Named<MergeState>(State), new MergeOutcome(Cause is null ? null : Named<MergeStopCause>(Cause), Words));

    private static T Named<T>(string text) where T : struct, Enum =>
        Enum.TryParse(text, out T value) && Enum.IsDefined(value) ? value : throw new FormatException(typeof(T).Name + " " + text);
}

/// <summary>The JSON of an automatic merge, generated at build time (Native AOT, no reflection): camel-case names, nulls left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredAutomaticMerge))]
internal sealed partial class StoredAutomaticMergeJson : JsonSerializerContext
{
    /// <summary>The text as it is (no \uXXXX for accents), as the proposals are written.</summary>
    public static StoredAutomaticMergeJson Documents { get; } = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    });
}
