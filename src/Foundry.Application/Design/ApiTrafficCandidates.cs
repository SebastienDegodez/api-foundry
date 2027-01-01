using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The candidate examples observed traffic gives one API (E2.3): where its contract was read (<c>microcks</c> or
/// <c>git</c>), the team spaces it belongs to (API ownership rule), the contract they are attached to and the classes of
/// its calls, one candidate each with the calls it stands for (E2.16). Every team sees them; only a team the owner admits,
/// its own, proposes them.
/// </summary>
public sealed record ApiTrafficCandidates(ApiIdentity Api, string Source, ApiOwner Owner, ContractDocument Contract, ObservedCases Cases)
{
    public const string Git = "git";

    /// <summary>What the mock makes of the candidates of an operation: some of a GraphQL API are never given (E1.11).</summary>
    internal IReadOnlyList<DesignNotice> Notices { get; init; } = [];

    /// <summary>The calls of a GraphQL API that give no example, by reason, the most frequent first (E2.3).</summary>
    public IReadOnlyList<UnreadCalls> Unread { get; init; } = [];

    /// <summary>One candidate per class, first appeared first.</summary>
    public ExampleSet Examples() => Cases.Candidates();
}
