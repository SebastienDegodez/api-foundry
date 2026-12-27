using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// Who outside the company would read an API again once it has an owner. In <c>Shared</c>, as <see cref="IAssignableApis"/>, and served by the
/// Catalogue, for the same reason.
/// </summary>
public interface IReadersOnceOwned
{
    /// <summary>
    /// Those of these APIs at this very moment, whatever became of them in the catalogue. Reads only what was decided about the partners and the
    /// visibility, never who owns an API: it is asked while an assignment is being recorded.
    /// </summary>
    Task<ReadersOnceOwnedOf> ReadAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);
}

/// <summary>The readers outside the company of one of the APIs that were asked.</summary>
public delegate ReadersOnceOwned ReadersOnceOwnedOf(ApiName api);
