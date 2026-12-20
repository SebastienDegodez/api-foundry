using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectReplayTestsUseCase"/> (FR-302): the most recent finished test of this name Microcks holds for
/// the service of a version replayed, read only with Foundry's read-only service account; none when it holds none. Refused
/// with <see cref="CatalogueMicrocksUnavailableException"/> when Microcks does not answer.
/// </summary>
public interface IReplayTestsGateway
{
    /// <summary>The most recent finished test named <paramref name="name"/> of this version; none when Microcks holds none.</summary>
    ValueTask<MicrocksReplayTest?> LastAsync(ApiIdentity replayed, string name, CancellationToken cancellationToken);
}

/// <summary>A finished replay test as Microcks keeps it: when it was launched, and each request it replayed.</summary>
public sealed record MicrocksReplayTest(DateTimeOffset LaunchedAt, IReadOnlyList<MicrocksReplayStep> Steps);

/// <summary>A request a replay test replayed: its operation (<c>POST /refunds</c>), its name and whether it passed.</summary>
public sealed record MicrocksReplayStep(string Operation, string Name, bool Passed);
