using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>The flow of an exchange (E2.4): the service.name and server.address of its span, untrusted text bounded (§11 Données).</summary>
public sealed class FlowTest
{
    [Fact]
    public void A_blank_or_too_long_service_or_host_reads_as_unknown_never_cut()
    {
        Assert.Equal(
            [Flow.Unnamed(), Flow.Unnamed(), new Flow(new ServiceName(new string('s', 255)), new HostName(new string('h', 253)))],
            new[]
            {
                Flow.Observed(" ", " "),
                Flow.Observed(new string('s', 256), new string('h', 254)),
                Flow.Observed(new string('s', 255), new string('h', 253)),
            });
        Assert.Throws<ArgumentException>(() => new ServiceName(" "));
        Assert.Throws<ArgumentException>(() => new ServiceName(new string('s', 256)));
        Assert.Equal(new ServiceName("s"), ServiceName.Read(" s "));
    }
}
