using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Sends the request of an example to the mock of an API in Microcks (FR-105, EP-001-S08) and gives back what the mock
/// answered, as it is: its status, whatever it is, its media type and its body as text. The call stays under the address of
/// the mock (<see cref="MockCall"/>); it carries only the headers of the example, never <c>Authorization</c>, <c>Cookie</c>,
/// <c>Host</c> nor a hop-by-hop header, and no token: neither the service account of Foundry nor the one of the person. A
/// redirect is not followed, it is the answer; no answer within the timeout (<c>foundry.microcks.timeout</c>), a connection
/// refused, an unknown host, or a body beyond <see cref="LongestBody"/> bytes is <see cref="MockUnreachableException"/>:
/// no answer is invented nor cut.
/// </summary>
internal sealed class MicrocksMocks(TimeSpan timeout) : IMicrocksMocksGateway
{
    /// <summary>The longest body read from a mock: 1 MiB.</summary>
    public const int LongestBody = 1024 * 1024;

    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    /// <summary>The headers a trial never sends: credentials, the host, and those of one connection only.</summary>
    private static readonly HashSet<string> Withheld = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Proxy-Authorization", "Cookie", "Host", "Connection", "Keep-Alive", "Proxy-Connection", "TE", "Trailer",
        "Transfer-Encoding", "Upgrade", "Content-Length",
    };

    public async Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mock);
        ArgumentNullException.ThrowIfNull(request);
        var call = MockCall.Within(mock, new RequestAddress(request.Path, request.Query))
            ?? throw new ArgumentException("the request of " + request.Example + " leaves the mock " + mock, nameof(request));
        using var message = Message(call.Address, request);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            var type = response.Content.Headers.NonValidated.TryGetValues("Content-Type", out var values) ? values.ToString() : null;
            var body = await BoundedAsync(response.Content, deadline.Token).ConfigureAwait(false);
            return new MockAnswer((int)response.StatusCode, response.Content.Headers.ContentType?.MediaType, ResponseText.Of(body, type));
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException or IOException
            && !cancellationToken.IsCancellationRequested)
        {
            throw new MockUnreachableException(unreachable);
        }
    }

    /// <summary>The request of the example as it is: its verb, the address of the call, its body and the headers it declares that a trial sends.</summary>
    private static HttpRequestMessage Message(Uri address, ImportedExampleRequest request)
    {
        var message = new HttpRequestMessage(new HttpMethod(request.Method), address);
        if (request.Body is { } body)
        {
            message.Content = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(body));
        }

        foreach (var header in request.Headers.Where(header => !Withheld.Contains(header.Key)))
        {
            if (!message.Headers.TryAddWithoutValidation(header.Key, header.Value))
            {
                message.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        return message;
    }

    /// <summary>The body of the answer, read up to <see cref="LongestBody"/> bytes; beyond, the mock is out of reach.</summary>
    private static async Task<byte[]> BoundedAsync(HttpContent content, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > LongestBody)
        {
            throw new IOException("the answer of the mock is beyond " + LongestBody + " bytes");
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var read = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (read.Length + count > LongestBody)
            {
                throw new IOException("the answer of the mock is beyond " + LongestBody + " bytes");
            }

            read.Write(buffer, 0, count);
        }

        return read.ToArray();
    }
}
