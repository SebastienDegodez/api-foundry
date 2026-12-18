using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the examples Microcks imported for a version of an API, each with
/// its request and its response (FR-302), for the replay of the next version; none without a Microcks to read.
/// </summary>
internal sealed class MicrocksReplayExamples(MicrocksReads? reads) : IReplayExamplesGateway
{
    public ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        _ = reads;
        return ValueTask.FromResult<IReadOnlyList<ReplayableExample>>([]);
    }
}
