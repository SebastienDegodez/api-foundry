using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ContractScores;

/// <summary>The scorings to do, one per API, kept with the state of the instance: a restart loses none.</summary>
public interface IScoringTaskRepository
{
    /// <summary>The task of this API; none while none was kept, or when it cannot be read: the next pass of the catalogue makes it again.</summary>
    Task<ScoringTask?> OfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The tasks of these APIs, in no order; without those that cannot be read.</summary>
    Task<IReadOnlyList<ScoringTask>> AmongAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);

    /// <summary>Keeps this task in place of the one of the same API.</summary>
    Task WriteAsync(ScoringTask task, CancellationToken cancellationToken);
}
