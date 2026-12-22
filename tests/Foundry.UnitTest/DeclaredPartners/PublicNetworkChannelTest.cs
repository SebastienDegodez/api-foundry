using System.Net;
using Foundry.Infrastructure.Security;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>
/// The channel towards the provider of a partner company (FR-603): an address an administrator types never makes Foundry call
/// its own network (server-side request forgery), whatever its writing, the name that hides it or a redirection.
/// </summary>
public sealed class PublicNetworkChannelTest
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::1")]
    [InlineData("::")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("64:ff9b::a00:1")]
    [InlineData("fe80::1")]
    [InlineData("fd00::1")]
    [InlineData("ff02::1")]
    [InlineData("2001:db8::1")]
    [InlineData("2002:a00:1::")]
    public void An_address_of_a_private_or_special_network_is_not_public(string address) =>
        Assert.False(PublicNetworkChannel.IsPublic(IPAddress.Parse(address)));

    [Theory]
    [InlineData("1.1.1.1")]
    [InlineData("172.32.0.1")]
    [InlineData("100.128.0.1")]
    [InlineData("::ffff:1.1.1.1")]
    [InlineData("2606:4700:4700::1111")]
    public void An_address_of_the_public_network_is(string address) => Assert.True(PublicNetworkChannel.IsPublic(IPAddress.Parse(address)));

    [Theory]
    [InlineData("http://1.1.1.1/", "is not reached by https")]
    [InlineData("https://127.0.0.1/", "is no address of the public network")]
    [InlineData("https://2130706433/", "is no address of the public network")]
    [InlineData("https://169.254.169.254/latest/meta-data", "is no address of the public network")]
    [InlineData("https://[::1]/", "is no address of the public network")]
    [InlineData("https://[::ffff:10.0.0.1]/", "is no address of the public network")]
    public async Task A_request_without_https_or_to_a_private_address_is_refused_before_any_connection(string address, string why)
    {
        using var client = new HttpClient(PublicNetworkChannel.Create());

        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri(address), TestContext.Current.CancellationToken));

        Assert.Contains(why, refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_name_that_resolves_to_a_private_address_is_refused_at_the_connection()
    {
        using var client = new HttpClient(PublicNetworkChannel.Create(useProxy: false));

        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri("https://localhost/"), TestContext.Current.CancellationToken));

        Assert.Contains("localhost is no address of the public network", refused.ToString(), StringComparison.Ordinal);
    }
}
