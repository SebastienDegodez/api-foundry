using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="PrepareVersionReplaysUseCase"/> (FR-302): the examples Microcks imported for a version of an API, each
/// with its request and its response as Microcks holds them, read only with Foundry's read-only service account; none when
/// Microcks holds no such version. Refused with <see cref="CatalogueMicrocksUnavailableException"/> when Microcks does not
/// answer. Owned by the catalogue: no page reads Microcks.
/// </summary>
public interface IReplayExamplesGateway
{
    /// <summary>The examples Microcks imported for this version of the API, by operation and name; none when it holds none.</summary>
    ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
