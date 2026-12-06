using Foundry.Infrastructure.Microcks;

namespace Foundry.Api.Settings;

/// <summary>
/// The Microcks of the instance as zone 6 of the Settings screen shows it (PRD §19, NFR-003): none configured; configured
/// and answering or not (<see cref="MicrocksHealth"/>); or configured with an address Foundry cannot ask, whose state is
/// unknown (<c>reachable</c> null), never a server error. Foundry only reads it: a Microcks outage never reaches Foundry's
/// own probes (PRD §11 Innocuité).
/// </summary>
internal sealed class MicrocksProbe(string? url, string serviceAccount, TimeSpan timeout)
{
    private readonly MicrocksHealth? health = url is null ? null : new MicrocksHealth(url, timeout);

    public async Task<MicrocksConnectionView> ConnectionAsync(CancellationToken cancellation) =>
        url is null || health is null
            ? new MicrocksConnectionView(false, null, null, false)
            : new MicrocksConnectionView(true, url, serviceAccount, await health.AnswersAsync(cancellation));
}
