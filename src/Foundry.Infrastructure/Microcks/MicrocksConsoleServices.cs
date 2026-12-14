using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The services Microcks holds (E2.10), as the divergence detail proposes their test: read by the same read-only adapter
/// as its contracts, the test launcher's address a path of the Microcks console Foundry is a module of, or of
/// <c>foundry.microcks.console-url</c> (its trailing slashes dropped) when Foundry runs on its own. A contract reader that
/// reads no service answers none.
/// </summary>
public sealed class MicrocksConsoleServices(IMicrocksContractsGateway contracts, string? console) : IMicrocksServicesGateway
{
    private readonly string? console = console?.TrimEnd('/') is { Length: > 0 } address ? address : null;

    public MicrocksService? ServiceOf(ApiIdentity api)
    {
        if (contracts is not IMicrocksServicesGateway services || services.ServiceOf(api) is not { } service)
        {
            return null;
        }

        return Addressed(service);
    }

    public async ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (contracts is not IMicrocksServicesGateway services
            || await services.ServiceOfAsync(api, cancellationToken).ConfigureAwait(false) is not { } service)
        {
            return null;
        }

        return Addressed(service);
    }

    private MicrocksService Addressed(MicrocksService service) =>
        console is null ? service : service with { TestLauncher = new Uri(console + service.TestLauncher.OriginalString) };
}
