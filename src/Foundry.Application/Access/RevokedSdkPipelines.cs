using Foundry.Application.Access.Published;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// The implementation of <see cref="IRevokedSdkPipelines"/>, by the rule of the domain (<see cref="TrustedPipelines.Revokes"/>). No entry point: the
/// downstream adapters call it through the interface.
/// </summary>
public sealed class RevokedSdkPipelines(IPipelineTrustJournalGateway journal) : IRevokedSdkPipelines
{
    public async Task<bool> IsRevokedAsync(ApiName api, RepositoryName repository, DateTimeOffset? givenAt, CancellationToken cancellationToken) =>
        (await journal.ReadAsync(cancellationToken)).Revokes(new SdkPipeline(new PipelineAccess(api, repository), givenAt is { } at ? new RoleTrace(string.Empty, at) : null));
}
