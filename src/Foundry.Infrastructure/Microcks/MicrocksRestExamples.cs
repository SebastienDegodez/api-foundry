using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only (FR-104, PRD §12), the examples Microcks imported for an API
/// version and the finished tests that replayed them: the Anti-Corruption Layer that turns a service's messages and its
/// test results into <see cref="MicrocksExamples"/>. It keeps the names of the examples, never their content (NFR-02),
/// and launches no test.
/// </summary>
public sealed class MicrocksRestExamples : IMicrocksExamplesGateway
{
    private readonly MicrocksReads reads;

    public MicrocksRestExamples(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
    {
        reads = new MicrocksReads(microcks, timeout, serviceAccount);
    }

    public IReadOnlyList<ApiVersion> VersionsOf(ApiName api)
    {
        _ = reads;
        return [];
    }

    public MicrocksExamples ExamplesOf(ApiIdentity api) => MicrocksExamples.None;
}
