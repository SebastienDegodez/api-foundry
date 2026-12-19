using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// A notice to the consumers as one JSON line (FR-303, NFR-02), the same in the file and in the database of the state: the
/// API, the forge, repository and number of the proposing pull request, both versions, the date, and each operation with
/// its key, its <c>operationId</c> and the services of the team that call it. Names and a date only. A line that cannot be
/// read is skipped and reported.
/// </summary>
internal static class ConsumerNoticeLines
{
    /// <summary>The line of this notice.</summary>
    internal static string LineOf(ConsumerNotice notice)
    {
        var ((proposal, versions), noticedAt) = notice.Heading;
        var repository = proposal.PullRequest.Repository;
        return JsonSerializer.Serialize(new ConsumerNoticeLine(
            new NoticedProposalLine(proposal.Api.Value, repository.Forge.Identifier, repository.Value, proposal.PullRequest.Number.Value),
            new NoticedVersionsLine(versions.Current.Value, versions.Proposed.Value), StoreFiles.InstantText(noticedAt),
            [.. notice.Operations.Select(operation => new NoticedOperationLine(
                operation.Operation.Key.Value, operation.Operation.Identifier?.Text, [.. operation.Services.Select(service => service.Text)])
            {
                Subscribed = operation.Subscribers.Count > 0 ? true : null,
            })]),
            ConsumerNoticeLineJson.Default.ConsumerNoticeLine);
    }

    /// <summary>
    /// The notices of these lines of this team space, in their order, a line that cannot be read skipped and reported to
    /// <paramref name="skipped"/>; an operation marked subscribed is one this team space is subscribed to.
    /// </summary>
    internal static TeamNotices NoticesOf(TeamSpaceId team, IEnumerable<string> lines, Action<string> skipped) =>
        TeamNotices.Of(lines.Select(line => Read(team, line, skipped)).OfType<ConsumerNotice>());

    private static ConsumerNotice? Read(TeamSpaceId team, string line, Action<string> skipped)
    {
        try
        {
            var read = JsonSerializer.Deserialize(line, ConsumerNoticeLineJson.Default.ConsumerNoticeLine);
            return read is
            {
                Proposal: { Api: not null, Forge: not null, Repository: not null } proposal, Versions: { Current: not null, Proposed: not null },
                At: not null, Operations: not null,
            }
                ? NoticeOf(team, read, Forge.Named(proposal.Forge))
                : Skipped(skipped);
        }
        catch (Exception error) when (error is JsonException or FormatException or ArgumentException or RepositoryLocationInvalidException)
        {
            return Skipped(skipped);
        }
    }

    private static ConsumerNotice NoticeOf(TeamSpaceId team, ConsumerNoticeLine line, Forge forge) => new(
        new NoticeHeading(new NoticedVersion(ProposalOf(line.Proposal!, forge), VersionsOf(line.Versions!)), StoreFiles.Instant(line.At!)),
        NoticedOperations.Of(line.Operations!.Where(operation => operation.Key is not null).Select(operation => new NoticedOperation(
            new OperationName(new OperationKey(operation.Key!), operation.Id is null ? null : new OperationId(operation.Id)),
            new NoticedConsumers(CallingServices.Of((operation.Services ?? []).Where(service => service is not null).Select(service => new ServiceName(service!))),
                operation.Subscribed is true ? [team] : [])))));

    private static VersionProposal ProposalOf(NoticedProposalLine proposal, Forge forge) =>
        new(new ApiName(proposal.Api!), new PullRequestKey(new RepositoryName(forge, proposal.Repository!), new PullRequestNumber(proposal.Number)));

    private static ComparedVersions VersionsOf(NoticedVersionsLine versions) => new(new ApiVersion(versions.Current!), new ApiVersion(versions.Proposed!));

    private static ConsumerNotice? Skipped(Action<string> skipped)
    {
        skipped("a notice to the consumers that cannot be read");
        return null;
    }
}

/// <summary>One notice as a line: what it is about, the versions compared, its date and its operations. Additions only.</summary>
internal sealed record ConsumerNoticeLine(NoticedProposalLine? Proposal, NoticedVersionsLine? Versions, string? At, IReadOnlyList<NoticedOperationLine>? Operations);

/// <summary>The proposal a notice is about: the API, and the forge, repository and number of the proposing pull request.</summary>
internal sealed record NoticedProposalLine(string? Api, string? Forge, string? Repository, int Number);

/// <summary>The version in force and the version proposed a notice names.</summary>
internal sealed record NoticedVersionsLine(string? Current, string? Proposed);

/// <summary>An operation a notice names, the services of the team that call it, and whether the team is subscribed to it (absent: not).</summary>
internal sealed record NoticedOperationLine(string? Key, string? Id, IReadOnlyList<string?>? Services)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Subscribed { get; init; }
}

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ConsumerNoticeLine))]
internal sealed partial class ConsumerNoticeLineJson : JsonSerializerContext;
