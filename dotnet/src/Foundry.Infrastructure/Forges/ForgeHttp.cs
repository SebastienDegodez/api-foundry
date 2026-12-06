using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The HTTP exchanges of a forge gateway, as Java's <c>HttpClient</c> sends them: no redirect followed, the connection and
/// each exchange, body included, bounded by the timeout, no lock held while waiting; the answer read in the charset of its
/// <c>Content-Type</c> (<c>BodyHandlers.ofString()</c>). A JSON body is sent compact, as Jackson's <c>toString()</c>
/// writes it, with <c>Content-Type: application/json</c> and nothing more. Native AOT: the body is written by hand from a
/// <see cref="JsonNode"/>, no reflection.
/// </summary>
internal sealed class ForgeHttp
{
    private static readonly string[] LoopbackHosts = ["localhost", "127.0.0.1", "[::1]", "::1"];

    /// <summary>
    /// Redirects are not followed, as Java's <c>HttpClient</c> does not. Shared by every gateway: the connection, like the
    /// whole exchange, is bounded by the timeout of each <see cref="Send"/>.
    /// </summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

    private readonly TimeSpan timeout;

    public ForgeHttp(TimeSpan timeout) => this.timeout = timeout;

    /// <summary>
    /// Whether a token may travel to this URL: <c>https</c>, or <c>http</c> on the loopback interface only (a simulated
    /// forge in a test container), the scheme compared ignoring case and the host as written (Java's <c>URI</c>).
    /// </summary>
    public static bool Secure(Uri api)
    {
        try
        {
            var address = ImporterUrl.Parse(api.OriginalString);
            return string.Equals(address.Scheme, "https", StringComparison.OrdinalIgnoreCase)
                || string.Equals(address.Scheme, "http", StringComparison.OrdinalIgnoreCase) && LoopbackHosts.Contains(address.Host, StringComparer.Ordinal);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>The configured base URL as written, its trailing slashes removed (Java's <c>replaceAll("/+$", "")</c>).</summary>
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
    /// The status and the text of the answer; <see cref="HttpRequestException"/>, <see cref="OperationCanceledException"/>
    /// (no answer within the timeout) or <see cref="IOException"/> when there is none.
    /// </summary>
    public (int Status, string Text) Send(HttpRequestMessage request)
    {
        using var deadline = new CancellationTokenSource(timeout);
        using var response = Client.Send(request, HttpCompletionOption.ResponseContentRead, deadline.Token);
        using var body = new MemoryStream();
        response.Content.ReadAsStream(deadline.Token).CopyTo(body);
        var contentType = response.Content.Headers.NonValidated.TryGetValues("Content-Type", out var type) ? type.ToString() : null;
        return ((int)response.StatusCode, ResponseText.Of(body.ToArray(), contentType));
    }

    /// <summary>Whether this exception tells a forge that did not answer.</summary>
    public static bool Unanswered(Exception exception) => exception is HttpRequestException or OperationCanceledException or IOException;

    /// <summary>The body compact, as Jackson's <c>JsonNode.toString()</c> writes it (no HTML escaping).</summary>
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
