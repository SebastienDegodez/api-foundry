using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Traffic;

/// <summary>
/// The APIs of the caller's team space that received traffic, each with its candidate examples (E2.3), and the contract
/// sources that did not answer.
/// </summary>
internal sealed record TrafficCandidatesView(IReadOnlyList<TrafficCandidatesView.ApiCandidates> Apis, IReadOnlyList<string> Unreached)
{
    private const string Incomplete = "IncompleteExchange";

    /// <summary>
    /// One API: where its contract was read, the team spaces it belongs to (none: without owner or unknown), whether the caller's team may
    /// propose its candidates (its own alone), how many candidates on how many operations, how many incomplete,
    /// how many calls were left out because the contract already had the most classes it keeps (E2.16), and how many because
    /// another example has their arguments, the only one the mock of a GraphQL API would give (E2.3); how many calls of a GraphQL API were not read, by reason.
    /// </summary>
    internal sealed record ApiCandidates(
        string ApiName,
        string ApiVersion,
        string Source,
        IReadOnlyList<string> Owners,
        bool Common,
        bool Changeable,
        long Candidates,
        long Operations,
        long Incomplete,
        long LeftOut,
        long SameArguments,
        IReadOnlyList<UnreadCallsOfReason> Unread);

    /// <summary>How many calls of a GraphQL API give no example, for one reason (<see cref="UnreadReason"/>).</summary>
    internal sealed record UnreadCallsOfReason(string Reason, long Calls);

    public static TrafficCandidatesView Of(TrafficCandidateList list, TeamSpaceId caller) =>
        new([.. list.Apis.Select(api => Api(api, caller))], list.Unreached);

    private static ApiCandidates Api(ApiTrafficCandidates api, TeamSpaceId caller)
    {
        var examples = api.Examples().Stream().ToList();
        return new ApiCandidates(api.Api.Name.Value, api.Api.Version.Value, api.Source, [.. api.Owner.Teams.Select(team => team.Value)],
            api.Owner.IsCommon(), api.Owner.Admits(caller), examples.Count, examples.Select(example => example.Operation()).Distinct().Count(),
            examples.Count(IsIncomplete), api.Cases.LeftOutCalls(), api.Cases.CallsOfSameArguments(),
            [.. api.Unread.Select(unread => new UnreadCallsOfReason(unread.Reason.Text(), unread.Calls))]);
    }

    /// <summary>Whether its response came without body: noted <c>IncompleteExchange</c>; a note <c>OutsideContract</c> is no incompleteness (E2.16).</summary>
    private static bool IsIncomplete(Example example) => example.Values().Notes.Any(note => note.Reason == Incomplete);
}
