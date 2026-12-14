using Foundry.Api.Traffic;
using Microsoft.Extensions.Configuration;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The address the OTLP receiver listens on (E2.1, setting <c>foundry.otlp.http.host</c>): the one the deployment names, every
/// interface (<c>0.0.0.0</c>) when it names none.
/// </summary>
public sealed class OtlpLimitsTest
{
    [Fact]
    public void The_receiver_listens_on_the_address_the_deployment_names_and_on_every_interface_otherwise()
    {
        var named = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["foundry:otlp:http:host"] = "127.0.0.1" }).Build();
        var unnamed = new ConfigurationBuilder().Build();

        Assert.Equal(("127.0.0.1", "0.0.0.0"), (OtlpLimits.From(named).Host, OtlpLimits.From(unnamed).Host));
    }
}
