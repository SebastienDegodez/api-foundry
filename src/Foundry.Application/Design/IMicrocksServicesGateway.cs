using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « Which Microcks service is this API, and where does Microcks launch its tests? » (E2.10). Reads only:
/// Foundry never triggers Microcks (principles 5 and 7). None when Microcks holds no such REST API; refuses with
/// <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IMicrocksServicesGateway
{
    MicrocksService? ServiceOf(ApiIdentity api);

    /// <summary>The async twin of <see cref="ServiceOf"/>: the same service, read without blocking.</summary>
    ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}

/// <summary>One service Microcks holds: the identifier Microcks gives it and the address of Microcks' test launcher for it (E2.10).</summary>
public sealed record MicrocksService(string Identifier, Uri TestLauncher);
