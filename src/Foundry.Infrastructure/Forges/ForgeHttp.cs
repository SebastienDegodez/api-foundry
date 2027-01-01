using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.Http;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The HTTP exchanges of a forge gateway: no redirect followed, the connection and each exchange, body included, bounded
/// by the timeout, no lock held while waiting; a read that meets a
/// passing failure is asked once more within that timeout (<see cref="ReadRetry"/>); the answer read in the charset of its <c>Content-Type</c> (UTF-8 when it
/// names none or an unknown one). A JSON body is sent compact, non-ASCII text unescaped, with
/// <c>Content-Type: application/json</c>. Native AOT: the body is written from a <see cref="JsonNode"/>, no reflection.
/// </summary>
internal sealed class ForgeHttp
{
    /// <summary>
    /// Redirects are not followed: a token is never sent elsewhere. Shared by every gateway: the connection, like the
    /// whole exchange, is bounded by the timeout of each <see cref="SendAsync"/>.
    /// </summary>
    private static readonly HttpClient Client = new(new ReadRetry(new SocketsHttpHandler { AllowAutoRedirect = false }, TimeProvider.System)) { Timeout = Timeout.InfiniteTimeSpan };

    private const int BufferSize = 81920;

    private readonly TimeSpan timeout;

    public ForgeHttp(TimeSpan timeout) => this.timeout = timeout;

    /// <summary>
    /// Whether a token may travel to this URL: <c>https</c>, or <c>http</c> on the loopback interface only (a simulated
    /// forge in a test container).
    /// </summary>
    public static bool Secure(Uri api) =>
        api.IsAbsoluteUri && (api.Scheme == Uri.UriSchemeHttps || api.Scheme == Uri.UriSchemeHttp && api.IsLoopback);

    /// <summary>The configured base URL as written, its trailing slashes removed.</summary>
    public static string Base(Uri api) => api.OriginalString.TrimEnd('/');

    /// <summary>A request to this address with these headers, and this JSON body when there is one.</summary>
    public static HttpRequestMessage Request(HttpMethod method, string address, IEnumerable<KeyValuePair<string, string>> headers, JsonNode? body)
    {
        var request = new HttpRequestMessage(method, new Uri(address, UriKind.Absolute));
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        if (body is not null)
        {
            request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(Text(body)));
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }
        return request;
    }

    /// <summary>
    /// The status, the text and the redirection of the answer, which is never followed here: the timeout bounds the exchange, the caller's token cancels it too, and the body
    /// is read in the charset it names. <see cref="HttpRequestException"/>, <see cref="OperationCanceledException"/> (no answer
    /// within the timeout) or <see cref="IOException"/> when there is none. An answer that says to ask again later (a server
    /// error, a quota spent), or one longer than <paramref name="longest"/> bytes, is no answer either: it decides nothing, least of all that a permission is missing.
    /// </summary>
    public async Task<(int Status, string Text, Uri? Location)> SendAsync(HttpRequestMessage request, CancellationToken cancellation, int longest = OutsideAnswer.Longest)
    {
        var (status, bytes, type, location) = await ExchangedAsync(request, longest + 1L, cancellation).ConfigureAwait(false);
        if (bytes.Length > longest)
        {
            throw new HttpRequestException(HttpRequestError.ConfigurationLimitExceeded, "the answer of the forge is longer than Foundry reads");
        }

        return (status, await TextOfAsync(bytes, type, cancellation).ConfigureAwait(false), location);
    }

    /// <summary>
    /// The status and the very bytes of the answer, as no charset reads them: what a file holds, its first <paramref name="most"/> bytes when it is
    /// longer. Bounded and refused as <see cref="SendAsync"/> says.
    /// </summary>
    public async Task<(int Status, byte[] Bytes)> SendForBytesAsync(HttpRequestMessage request, long most, CancellationToken cancellation)
    {
        var (status, bytes, _, _) = await ExchangedAsync(request, most, cancellation).ConfigureAwait(false);
        return (status, bytes);
    }

    private async Task<(int Status, byte[] Bytes, MediaTypeHeaderValue? Type, Uri? Location)> ExchangedAsync(HttpRequestMessage request, long most, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(timeout);
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
        if (SaysLater(response))
        {
            throw Later(response);
        }

        var bytes = await FirstBytesAsync(response.Content, most, deadline.Token).ConfigureAwait(false);
        var type = response.Content.Headers.ContentType;
        return response.StatusCode == HttpStatusCode.Forbidden && (await TextOfAsync(bytes, type, deadline.Token).ConfigureAwait(false)).Contains("rate limit", StringComparison.OrdinalIgnoreCase)
            ? throw Later(response)
            : ((int)response.StatusCode, bytes, type, response.Headers.Location);
    }

    private static async Task<byte[]> FirstBytesAsync(HttpContent content, long most, CancellationToken cancellation)
    {
        await using var body = await content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        using var kept = new MemoryStream();
        var buffer = new byte[BufferSize];
        while (kept.Length < most && await body.ReadAsync(buffer.AsMemory(0, (int)Math.Min(BufferSize, most - kept.Length)), cancellation).ConfigureAwait(false) is var count and > 0)
        {
            kept.Write(buffer, 0, count);
        }

        return kept.ToArray();
    }

    private static async Task<string> TextOfAsync(byte[] bytes, MediaTypeHeaderValue? type, CancellationToken cancellation)
    {
        using var reader = new StreamReader(new MemoryStream(bytes), Charset(type));
        return await reader.ReadToEndAsync(cancellation).ConfigureAwait(false);
    }

    private static bool SaysLater(HttpResponseMessage response) =>
        response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError
        || (response.StatusCode == HttpStatusCode.Forbidden && IsOverQuota(response));

    /// <summary>
    /// GitHub answers 403 both for a permission missing and for a quota spent, told apart by these headers, else by the words
    /// « rate limit » of its message.
    /// </summary>
    private static bool IsOverQuota(HttpResponseMessage response) =>
        response.Headers.RetryAfter is not null
        || (response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.Contains("0"));

    private static HttpRequestException Later(HttpResponseMessage response) =>
        new("the forge answered " + ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture) + ": ask again later", null, response.StatusCode);

    /// <summary>The charset the answer names; UTF-8 when it names none, or one .NET does not know.</summary>
    private static Encoding Charset(MediaTypeHeaderValue? contentType)
    {
        try
        {
            return contentType?.CharSet is { Length: > 0 } name ? Encoding.GetEncoding(name.Trim('"')) : Encoding.UTF8;
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8;
        }
    }

    /// <summary>Whether this exception tells a forge that did not answer.</summary>
    public static bool Unanswered(Exception exception) => exception is HttpRequestException or OperationCanceledException or IOException;

    /// <summary>The body compact, without HTML escaping.</summary>
    public static string Text(JsonNode node)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            node.WriteTo(writer);
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
