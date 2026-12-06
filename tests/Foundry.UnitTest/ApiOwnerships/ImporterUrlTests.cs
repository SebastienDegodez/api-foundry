using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>An importer URL read as <c>java.net.URI</c> reads it (host, port): each expectation was produced by a scratch Java program (JDK 21).</summary>
public sealed class ImporterUrlTests
{
    private static readonly ImporterRepositories Repositories = new(new Uri("https://api.github.com"), new Uri("https://dev.azure.com"));

    [Theory]
    [InlineData("https://github.com:99999999999/o/n")]
    [InlineData("https://github.com:2147483648/o/n")]
    [InlineData("http://a@b@host/x")]
    [InlineData("http://ex_ample.com/x")]
    [InlineData("http://1.2.3/x")]
    [InlineData("http://-a.com/x")]
    [InlineData("http://host:port/x")]
    public void A_server_Java_does_not_read_has_no_host_and_names_no_repository(string url)
    {
        Assert.Null(ImporterUrl.Parse(url).Host);
        Assert.Null(Repositories.Of(url));
    }

    [Fact]
    public void A_port_that_overflows_is_no_repository_not_an_error() =>
        Assert.Null(Repositories.Of("https://github.com:99999999999/payments/order-api/raw/main/openapi.yaml"));

    [Theory]
    [InlineData("http://host/x", "host", -1)]
    [InlineData("http://host:/x", "host", -1)]
    [InlineData("http://host:8080/x", "host", 8080)]
    [InlineData("http://user:secret@host:81/x", "host", 81)]
    [InlineData("http://LOCALHOST/x", "LOCALHOST", -1)]
    [InlineData("http://[::1]:80/x", "[::1]", 80)]
    [InlineData("http://123/x", "123", -1)]
    [InlineData("http://1.2.3.4/x", "1.2.3.4", -1)]
    [InlineData("http://host./x", "host.", -1)]
    public void A_server_Java_reads_has_its_host_as_written_and_its_port(string url, string host, int port)
    {
        var parsed = ImporterUrl.Parse(url);

        Assert.Equal(host, parsed.Host);
        Assert.Equal(port, parsed.Port);
    }

    [Theory]
    [InlineData("http://host/a[b]c")]
    [InlineData("http://host/a#b#c")]
    [InlineData("http://[bad/x")]
    [InlineData("http://ho]st/x")]
    [InlineData("http://host/a b")]
    public void A_text_Java_does_not_read_is_not_a_URL(string url)
    {
        Assert.Throws<ArgumentException>(() => ImporterUrl.Parse(url));
        Assert.Null(Repositories.Of(url));
    }

    [Theory]
    [InlineData("http://host/a?b[c]=d")]
    [InlineData("http://host/a#b[c]")]
    [InlineData("http://host/a?b#c?d")]
    public void A_bracket_is_fine_in_a_query_or_a_fragment(string url) => Assert.Equal("host", ImporterUrl.Parse(url).Host);

    [Fact]
    public void A_service_account_endpoint_on_LOCALHOST_in_capitals_is_not_loopback_as_in_Java() =>
        Assert.Throws<ArgumentException>(() => new MicrocksServiceAccount(new Uri("http://LOCALHOST:8080/token"), "reader", "secret"));

    [Fact]
    public void A_repository_is_still_read_from_a_normal_URL() =>
        Assert.Equal(new RepositoryName(Forge.GitHub, "payments/order-api"), Repositories.Of("https://github.com/payments/order-api/raw/main/openapi.yaml"));
}
