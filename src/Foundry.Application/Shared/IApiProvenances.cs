using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// Who owns the APIs of the catalogue now, and what tells it (A4.4). In <c>Shared</c>, as <see cref="IAssignableApis"/>, and served by the
/// Catalogue, for the same reason: Team context asks for it and the Catalogue already reads Team context.
/// </summary>
public interface IApiProvenances
{
    /// <summary>
    /// Every API with a contract, the private ones included, which whoever asks keeps from a person who must not be told of them; none
    /// before the first pass. It reads the assignments: never ask it while one is being recorded.
    /// </summary>
    Task<KnownApiProvenances> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>The APIs with a contract, and the names of those private to their owner team (A5.2).</summary>
public sealed record KnownApiProvenances(IReadOnlyList<ApiProvenance> Apis, IReadOnlySet<ApiName> Private);
