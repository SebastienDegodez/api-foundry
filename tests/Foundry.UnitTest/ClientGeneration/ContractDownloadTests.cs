using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Forges;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>What stops the reading of a contract at an address (EP-004-S13): time, size, bytes that are no text; only the host is ever told.</summary>
public sealed class ContractDownloadTests
{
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
    public async Task A_contract_of_the_largest_size_is_read_and_one_byte_more_is_refused()
    {
        Assert.Equal(ReadingLimits.Characters, (await ReadAsync(new byte[ReadingLimits.Characters])).Length);

        var refused = await Assert.ThrowsAsync<ContractDownloadRefusedException>(() => ReadAsync(new byte[ReadingLimits.Characters + 1]));

        Assert.Equal((ContractDownloadRefusedException.TooLarge, "127.0.0.1"), (refused.Reason, refused.Host));
    }

    [Fact]
    public async Task Bytes_that_are_no_UTF_8_text_are_refused()
    {
        var refused = await Assert.ThrowsAsync<ContractDownloadRefusedException>(() => ReadAsync([0xFF, 0xFE, 0x00]));

        Assert.Equal((ContractDownloadRefusedException.NotText, "127.0.0.1"), (refused.Reason, refused.Host));
    }

    [Fact]
    public async Task A_person_who_gives_up_is_no_failure_of_the_server()
    {
        using var silent = new SilentServer();
        using var download = new ContractDownload(SilentServer.Patience);
        using var stopped = new CancellationTokenSource(SilentServer.Timeout);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => download.ReadAsync(silent.Uri, stopped.Token));
    }

    /// <summary>The text read from a server that answers these bytes once, without giving their length.</summary>
    private static async Task<string> ReadAsync(byte[] body)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var download = new ContractDownload(SilentServer.Patience);
        var reading = download.ReadAsync(new Uri("http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/"), TestContext.Current.CancellationToken);
        using (var connection = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken))
        {
            var stream = connection.GetStream();
            await stream.ReadAtLeastAsync(new byte[4096], 1, cancellationToken: TestContext.Current.CancellationToken);
            try
            {
                await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nConnection: close\r\n\r\n"), TestContext.Current.CancellationToken);
                await stream.WriteAsync(body, TestContext.Current.CancellationToken);
            }
            catch (IOException)
            {
                // The reader hung up: the answer was too large.
            }
        }
        return await reading;
    }
}
