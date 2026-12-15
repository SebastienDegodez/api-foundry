using Foundry.Application.Design.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the examples Microcks imported and the tests that replayed them (FR-104), read with Foundry's read-only service
/// account. Only reads: Foundry never launches a test nor writes anything in Microcks (PRD §12, 2026-12-09). Only the
/// projection reads it, never a page. Microcks out of reach is <c>MicrocksUnavailableException</c>.
/// </summary>
public interface IMicrocksExamplesGateway
{
    /// <summary>The versions of the REST API of this name Microcks holds; none when it holds none.</summary>
    ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The examples Microcks imported for this API version and its finished tests; none when it does not hold it.</summary>
    ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
