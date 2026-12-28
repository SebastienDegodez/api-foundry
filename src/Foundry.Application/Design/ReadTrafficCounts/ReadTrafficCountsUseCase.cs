using Foundry.Application.Shared;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.TrafficCountsViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReadTrafficCountsQuery"/> (FR-102, FR-103, NFR-02): the summed counts of each API the team space owns
/// or shares, an API in both sources being one, each operation of its contract with its counts, or « no traffic
/// observed » when none counted it, never an alert (E2.10). Reads the counts only, never the traffic in memory.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ReadTrafficCountsUseCase(
    IKeptSummedTrafficCountsGateway summed,
    ITeamContractSources teamContracts,
    IContractReaderGateway contractReader,
    IUserAuthorization user)
{
    public async ValueTask<TrafficCountsViewModel> HandleAsync(ReadTrafficCountsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var teamSpaceId = query.TeamSpaceId;
        var sum = await summed.ReadAsync(teamSpaceId, cancellationToken);
        var shown = new HashSet<ApiIdentity>();
        var read = await TeamRestContracts.OfAsync(await teamContracts.OfAsync(teamSpaceId, cancellationToken), contractReader.ReadAsync, cancellationToken);
        ValueList<ApiCountsView> apis = [.. read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => shown.Add(contract.Contract.Api))
            .Select(contract => Api(contract.Contract, sum?.Of(contract.Contract.Api)))];
        var window = new ObservationWindow(sum?.Window ?? TimeSpan.Zero);
        return new TrafficCountsViewModel(sum?.CountedAt, window.Days, window.Hours, apis);
    }

    private static ApiCountsView Api(RestContract contract, SummedTrafficCounts.ApiCounts? counted) =>
        new(contract.Api.Name.Value, contract.Api.Version.Value,
            [.. contract.OperationKeys().Select(operation => counted?.Of(operation) is { } observed ? Observed(observed) : Unobserved(operation))]);

    /// <summary>An operation nobody called: no traffic observed, never reported (E2.10), none of its counts.</summary>
    private static OperationCountsView Unobserved(OperationKey operation) =>
        new(operation.Value, NoTrafficObserved, NotReported, null, [], [], null, null);

    private static OperationCountsView Observed(SummedTrafficCounts.OperationCounted operation)
    {
        ValueList<DivergenceCountView> divergences = [.. operation.Divergences.Select(Divergence).OfType<DivergenceCountView>()];
        var breaking = divergences.Count(divergence => divergence.Impact == DivergenceImpact.Breaking.Identifier());
        var nonBreaking = divergences.Count - breaking;
        return new OperationCountsView(
            operation.Operation,
            TrafficObserved,
            Impact(breaking, nonBreaking),
            operation.Calls,
            [.. operation.Fields.Select(field => new FieldCountView(field.Part, string.Join('.', field.Path), field.Calls))],
            divergences,
            breaking,
            nonBreaking);
    }

    /// <summary>Breaking when one divergence is, non-breaking when there are only such, <c>none</c> without divergence.</summary>
    private static string Impact(int breaking, int nonBreaking)
    {
        if (breaking > 0)
        {
            return DivergenceImpact.Breaking.Identifier();
        }

        return nonBreaking > 0 ? DivergenceImpact.NonBreaking.Identifier() : NoDivergence;
    }

    /// <summary>A divergence with the impact of its rule; none for a rule this version does not know.</summary>
    private static DivergenceCountView? Divergence(SummedTrafficCounts.DivergenceCounted divergence) =>
        DivergenceRule.Values.FirstOrDefault(rule => rule.Identifier() == divergence.Rule) is { } rule
            ? new DivergenceCountView(
                divergence.Part, divergence.Location, string.Join('.', divergence.Path), divergence.Rule, rule.Impact.Identifier(), divergence.Calls)
            : null;
}
