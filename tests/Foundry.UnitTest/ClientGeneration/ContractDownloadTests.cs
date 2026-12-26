using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Forges;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>What the reading of a contract at an address accepts and what stops it (EP-004-S13); only the host is ever told.</summary>
public sealed class ContractDownloadTests
{
    private const string Ok = "HTTP/1.1 200 OK\r\nConnection: close\r\n\r\n";

    [Theory]
    [InlineData("https://contracts.acme.test/a.yaml?token=x", true)]
    [InlineData("HTTPS://société_a.test/a[1] b.yaml", true)]
    [InlineData("http://localhost:8080/a.yaml", true)]
    [InlineData("http://contracts.acme.test/a.yaml", false)]
    [InlineData("https://karim:s3cret@contracts.acme.test/a.yaml", false)]
    [InlineData("ftp://localhost/a.yaml", false)]
    public void Only_an_address_nobody_on_the_way_can_change_is_read(string address, bool accepted) =>
        Assert.Equal(accepted, ContractDownload.Accepts(new Uri(address)));

    [Fact]
    public void A_person_waits_thirty_seconds_at_most() => Assert.Equal(TimeSpan.FromSeconds(30), ContractDownload.Patience);

    [Fact]
    public async Task A_server_that_never_answers_is_given_up_in_time_by_its_host_alone()
    {
        using var silent = new SilentServer();
        using var download = new ContractDownload(SilentServer.Timeout);

        var refused = await Assert.ThrowsAsync<ContractDownloadRefusedException>(() =>
            download.ReadAsync(new Uri(silent.Uri, "acme.yaml?token=s3cret"), TestContext.Current.CancellationToken).WaitAsync(SilentServer.Patience, TestContext.Current.CancellationToken));

        Assert.Equal((ContractDownloadRefusedException.Unreachable, "127.0.0.1", null), (refused.Reason, refused.Host, refused.Status));
        Assert.DoesNotContain("s3cret", refused.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_body_that_never_ends_is_given_up_in_time()
    {
        var refused = await Assert.ThrowsAsync<ContractDownloadRefusedException>(() =>
            ReadAsync(SilentServer.Timeout, stays: true, "HTTP/1.1 200 OK\r\nContent-Length: 100\r\n\r\nopenapi").WaitAsync(SilentServer.Patience, TestContext.Current.CancellationToken));

        Assert.Equal(ContractDownloadRefusedException.Unreachable, refused.Reason);
    }

    [Fact]
    public async Task A_contract_of_the_largest_size_is_read_and_one_byte_more_is_refused()
    {
        Assert.Equal(ReadingLimits.Characters, (await ReadAsync(Ok + new string('a', ReadingLimits.Characters))).Length);

        await RefusedAsync(ContractDownloadRefusedException.TooLarge, null, Ok + new string('a', ReadingLimits.Characters + 1));
    }

    [Fact]
    public Task A_refusal_is_told_by_its_status_whatever_the_size_of_its_page() =>
        RefusedAsync(ContractDownloadRefusedException.Refused, 404, "HTTP/1.1 404 Not Found\r\nConnection: close\r\n\r\n" + new string('a', ReadingLimits.Characters + 1));

    [Fact]
    public Task Bytes_that_are_no_UTF_8_text_are_refused() => RefusedAsync(ContractDownloadRefusedException.NotText, null, Ok + "\u00FF\u00FE");

    [Fact]
    public Task A_web_page_is_no_contract() => RefusedAsync(ContractDownloadRefusedException.WebPage, null, Ok + "\n<!DOCTYPE html><title>Sign in</title>");

    [Fact]
    public async Task A_passing_failure_is_asked_once_more() =>
        Assert.Equal("openapi", await ReadAsync("HTTP/1.1 503 Busy\r\nConnection: close\r\n\r\n", Ok + "openapi"));

    [Fact]
    public async Task A_redirection_is_followed() =>
        Assert.Equal("openapi", await ReadAsync("HTTP/1.1 302 Found\r\nLocation: /latest.yaml\r\nConnection: close\r\n\r\n", Ok + "openapi"));

    [Fact]
    public Task A_redirection_to_http_on_another_machine_is_refused() =>
        RefusedAsync(ContractDownloadRefusedException.Redirected, null, "HTTP/1.1 302 Found\r\nLocation: http://contracts.acme.test/a.yaml\r\nConnection: close\r\n\r\n");

    [Fact]
    public Task Redirections_without_end_are_refused() =>
        RefusedAsync(ContractDownloadRefusedException.Refused, 302, [.. Enumerable.Repeat("HTTP/1.1 302 Found\r\nLocation: /again\r\nConnection: close\r\n\r\n", 6)]);

    [Fact]
    public async Task A_person_who_gives_up_is_no_failure_of_the_server()
    {
        using var silent = new SilentServer();
        using var download = new ContractDownload(SilentServer.Patience);
        using var stopped = new CancellationTokenSource(SilentServer.Timeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => download.ReadAsync(silent.Uri, stopped.Token));
    }

    private static async Task RefusedAsync(string reason, int? status, params string[] answers)
    {
        var refused = await Assert.ThrowsAsync<ContractDownloadRefusedException>(() => ReadAsync(answers));

        Assert.Equal((reason, "127.0.0.1", status), (refused.Reason, refused.Host, refused.Status));
    }

    private static Task<string> ReadAsync(params string[] answers) => ReadAsync(SilentServer.Patience, stays: false, answers);

    /// <summary>The text read from a server that gives each request the next of these answers, byte for byte, then hangs up unless it stays.</summary>
    private static async Task<string> ReadAsync(TimeSpan patience, bool stays, params string[] answers)
    {
        var token = TestContext.Current.CancellationToken;
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var download = new ContractDownload(patience);
        var reading = download.ReadAsync(new Uri("http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/"), token);
        foreach (var answer in answers)
        {
            using var connection = await listener.AcceptTcpClientAsync(token);
            var stream = connection.GetStream();
            await stream.ReadAtLeastAsync(new byte[4096], 1, cancellationToken: token);
            try
            {
                await stream.WriteAsync(Encoding.Latin1.GetBytes(answer), token);
            }
            catch (IOException)
            {
                // The reader hung up: it had read enough to refuse.
            }
            if (stays)
            {
                return await reading;
            }
        }
        return await reading;
    }
}
