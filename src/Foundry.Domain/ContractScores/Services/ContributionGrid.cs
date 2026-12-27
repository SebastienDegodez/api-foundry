namespace Foundry.Domain.ContractScores;

/// <summary>
/// The needs Foundry and Microcks answer beside the contract: one grid for the whole instance, no team changes it. Each need, its
/// check and its proof are in <c>docs/domain/event-model/contract-score/grid.md</c>. A need without anything to judge leaves the total.
/// </summary>
public static class ContributionGrid
{
    private static readonly GridNeed[] Needs =
    [
        new(new Need("mock", api => api.Operations.Mocked), 10),
        new(new Need("reviewed-examples", api => api.Operations.Reviewed), 10),
        new(new Need("owner", api => api.Owner()), 5),
    ];

    /// <summary>What is added to this API.</summary>
    public static Contribution Count(ApiInUse api) => new([.. Needs.SelectMany(need => need.PointsOf(api))]);

    /// <summary>A need: its code, which never changes once published, and what it finds in an API.</summary>
    private sealed record Need(string Code, Func<ApiInUse, Share> Judge);

    /// <summary>A need the grid counts, and the points it is worth.</summary>
    private sealed record GridNeed(Need Need, int Worth)
    {
        /// <summary>The points this API earns on it; none when the API holds nothing it judges.</summary>
        internal IEnumerable<NeedPoints> PointsOf(ApiInUse api) =>
            Need.Judge(api) is var share && share.HasSubject() ? [new NeedPoints(Need.Code, share.Of(Worth))] : [];
    }
}
