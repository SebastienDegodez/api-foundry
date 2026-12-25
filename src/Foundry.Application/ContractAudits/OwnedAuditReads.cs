using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// What <see cref="OwnedAuditLists"/> reads of <see cref="IOwnedAuditSources"/>, held as functions so that no port is held
/// (an async state machine that took the port would hold it): the kept audits, the imported APIs with their owners, the
/// repository a team space declares, the owner of a repository, the APIs assigned and the primary source. Reads only.
/// </summary>
internal sealed record OwnedAuditReads(
    Func<TeamSpaceId, CancellationToken, ValueTask<AuditsKept>> KeptAsync,
    Func<CancellationToken, ValueTask<IReadOnlyList<ImportedApiOwner>>> ImportedApisAsync,
    Func<RepositoryName, CancellationToken, ValueTask<ApiOwner>> OwnerOfRepositoryAsync,
    Func<TeamSpaceId, CancellationToken, ValueTask<RepositoryName?>> DeclaredRepositoryAsync,
    Func<TeamSpaceId, CancellationToken, ValueTask<PrimarySource>> PrimarySourceOfAsync,
    Func<CancellationToken, ValueTask<AssignedApis>> AssignedAsync)
{
    /// <summary>The reads of these sources, each given as its method.</summary>
    internal static OwnedAuditReads Of(IOwnedAuditSources sources) =>
        new(sources.KeptAsync, sources.ImportedApisAsync, sources.OwnerOfRepositoryAsync, sources.DeclaredRepositoryAsync, sources.PrimarySourceOfAsync, sources.AssignedAsync);
}
