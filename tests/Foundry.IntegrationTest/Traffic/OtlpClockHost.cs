using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// An Api host whose clock the test moves (<see cref="ManualClock"/>): the read timeout that closes a connection awaiting a
/// request (30 s) and the pass every ten minutes run when the test moves it, never on the clock of the machine; at most 2
/// connections open, 3 from one address.
/// </summary>
public sealed class OtlpClockHost : OtlpHost
{
    public static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(30);

    internal ManualClock Clock { get; } = new(new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero));

    /// <summary>Moves the clock that much forward.</summary>
    internal void Move(TimeSpan by) => Clock.MoveTo(Clock.GetUtcNow() + by);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("foundry:otlp:http:read-timeout-seconds", "30");
        builder.UseSetting("foundry:otlp:http:max-connections", "2");
        builder.UseSetting("foundry:otlp:http:max-connections-per-address", "3");
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
    }
}
