using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// An agent speaking MCP to API Foundry MCP over streamable HTTP, as an MCP client does, and the browser of the person who
/// connects it: it initializes a session with its agent token, lists and calls tools, and when a call asks the person to
/// connect (a URL elicitation, JSON-RPC error -32042) it opens the page as Karim's browser would, goes through the page « Connecter un agent » of
/// Foundry (<c>connect</c>), signs Karim in at the identity provider, and calls again. Every answer API Foundry MCP gives, headers and body, to the agent or to the
/// person's browser, is kept in <see cref="Seen"/> (AC-05); what the identity provider answers the person is not.
/// </summary>
public sealed partial class McpAgent(string address, string identityProvider, Func<Uri, Task<Uri>> connect) : IDisposable
{
    private const string ProtocolVersion = "2025-06-18";
    private const int ElicitationRequired = -32042;

    private readonly HttpClient mcp = new();
    private readonly Dictionary<string, string> jar = new(StringComparer.Ordinal);
    private readonly StringBuilder seen = new();
    private string? session;
    private int id;

    /// <summary>Everything the agent and the person received.</summary>
    public string Seen => seen.ToString();

    /// <summary>What it writes itself in the header by which the front names an agent; none, no header.</summary>
    public string? Claimed { get; set; }

    /// <summary>The agent token it presents; none, no Authorization header.</summary>
    public string? Token { get; set; }

    /// <summary>Opens a session: <c>initialize</c>, its status and answer; the session is kept when the server opens one.</summary>
    public async Task<(HttpStatusCode Status, JsonNode? Answer)> InitializeAsync()
    {
        var (status, answer, headers) = await RpcAsync("initialize", new JsonObject
        {
            ["protocolVersion"] = ProtocolVersion,
            ["capabilities"] = new JsonObject { ["elicitation"] = new JsonObject { ["url"] = new JsonObject() } },
            ["clientInfo"] = new JsonObject { ["name"] = "foundry-integration-test", ["version"] = "1" },
        });
        session = headers.TryGetValues("Mcp-Session-Id", out var values) ? values.Single() : session;
        return (status, answer);
    }

    /// <summary>The names of the tools the server lists.</summary>
    public async Task<IReadOnlyList<string>> ToolsAsync()
    {
        var (_, answer, _) = await RpcAsync("tools/list", new JsonObject());
        return [.. answer!["result"]!["tools"]!.AsArray().Select(tool => tool!["name"]!.GetValue<string>())];
    }

    /// <summary>
    /// Calls a tool with a text <c>q</c>: when the server asks the person to connect first, Karim connects in his
    /// browser and the agent calls again. The text of the result, as the server answered it, and whether it is an error.
    /// </summary>
    public Task<(string Text, bool IsError)> SearchAsync(string tool, string text) =>
        CallAsync(tool, new JsonObject { ["q"] = text });

    /// <summary>
    /// Calls a tool with its arguments: when the server asks the person to connect first, Karim connects in his browser and
    /// the agent calls again. The text of the result, as the server answered it, and whether it is an error.
    /// </summary>
    public async Task<(string Text, bool IsError)> CallAsync(string tool, JsonObject arguments)
    {
        var call = new JsonObject { ["name"] = tool, ["arguments"] = arguments };
        var (_, answer, _) = await RpcAsync("tools/call", call.DeepClone());
        if (answer?["error"]?["code"]?.GetValue<int>() == ElicitationRequired)
        {
            await ConnectAsKarimAsync(answer["error"]!["data"]!["elicitations"]![0]!["url"]!.GetValue<string>());
            (_, answer, _) = await RpcAsync("tools/call", call.DeepClone());
        }

        var result = answer?["result"] ?? throw new InvalidOperationException("tools/call answered no result: " + answer?.ToJsonString());
        return (result["content"]![0]!["text"]!.GetValue<string>(), result["isError"]?.GetValue<bool>() ?? false);
    }

    /// <summary>One JSON-RPC call to the server; its status, its answer (none for an empty body) and its headers.</summary>
    public async Task<(HttpStatusCode Status, JsonNode? Answer, HttpResponseHeaders Headers)> RpcAsync(string method, JsonNode parameters)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, address)
        {
            Content = new StringContent(
                new JsonObject { ["jsonrpc"] = "2.0", ["id"] = ++id, ["method"] = method, ["params"] = parameters }.ToJsonString(),
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        if (Token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }

        if (Claimed is not null)
        {
            request.Headers.Add("X-Foundry-Agent", Claimed);
        }

        if (session is not null)
        {
            request.Headers.Add("Mcp-Session-Id", session);
            request.Headers.Add("MCP-Protocol-Version", ProtocolVersion);
        }

        using var response = await mcp.SendAsync(request);
        var body = await KeepAsync(response);
        return (response.StatusCode, Answer(body), response.Headers);
    }

    /// <summary>
    /// Karim's browser on the page the server gave: the page sends it to Foundry, then to the identity provider, Karim signs in, the identity
    /// provider sends him back to the server, which keeps his own token for the Foundry API.
    /// </summary>
    private async Task ConnectAsKarimAsync(string page)
    {
        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        using var browser = new HttpClient(handler);
        using var opened = await BrowseAsync(browser, HttpMethod.Get, new Uri(page), null);
        var signIn = opened.Headers.Location ?? throw new InvalidOperationException("the elicitation page sent the person nowhere");
        signIn = await connect(signIn);
        if (!signIn.AbsoluteUri.StartsWith(identityProvider, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("the elicitation page sent the person to " + signIn);
        }

        using var login = await BrowseAsync(browser, HttpMethod.Get, signIn, null);
        var action = WebUtility.HtmlDecode(FormAction().Match(await login.Content.ReadAsStringAsync()).Groups[1].Value);
        using var credentials = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = "karim", ["password"] = "karim-password" });
        using var signedIn = await BrowseAsync(browser, HttpMethod.Post, new Uri(action), credentials);
        var callback = signedIn.Headers.Location
            ?? throw new InvalidOperationException($"the identity provider did not send Karim back: {(int)signedIn.StatusCode} {await signedIn.Content.ReadAsStringAsync()}");
        using var connected = await BrowseAsync(browser, HttpMethod.Get, callback, null);
        var shown = await connected.Content.ReadAsStringAsync();
        if (connected.StatusCode != HttpStatusCode.OK || !shown.Contains("API Foundry", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"the page after sign-in: {(int)connected.StatusCode} {shown}");
        }
    }

    /// <summary>
    /// One request of the browser, its cookies sent back as a browser sends them to a site on localhost, even those marked
    /// Secure over plain HTTP; the answer is kept.
    /// </summary>
    private async Task<HttpResponseMessage> BrowseAsync(HttpClient browser, HttpMethod method, Uri target, HttpContent? content)
    {
        using var request = new HttpRequestMessage(method, target) { Content = content };
        if (jar.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", jar.Select(cookie => cookie.Key + "=" + cookie.Value)));
        }

        var response = await browser.SendAsync(request);
        foreach (var set in response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [])
        {
            var pair = set.Split(';')[0].Split('=', 2);
            jar[pair[0].Trim()] = pair.Length > 1 ? pair[1] : string.Empty;
        }

        // What the identity provider answers the person (its own session cookies among them) is not API Foundry MCP's.
        if (target.Authority == new Uri(address).Authority)
        {
            await KeepAsync(response);
        }

        return response;
    }

    private async Task<string> KeepAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        seen.AppendLine(response.StatusCode.ToString());
        foreach (var header in response.Headers.Concat(response.Content.Headers))
        {
            seen.Append(header.Key).Append(": ").AppendLine(string.Join(", ", header.Value));
        }

        seen.AppendLine(body);
        return body;
    }

    /// <summary>The JSON-RPC answer of a body, plain JSON or the data of a server-sent event; none for an empty body.</summary>
    private static JsonNode? Answer(string body)
    {
        var trimmed = body.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.StartsWith('{'))
        {
            return JsonNode.Parse(trimmed);
        }

        var data = trimmed.Split('\n').Where(line => line.StartsWith("data:", StringComparison.Ordinal)).Select(line => line[5..].Trim()).LastOrDefault();
        return data is null ? null : JsonNode.Parse(data);
    }

    public void Dispose() => mcp.Dispose();

    [GeneratedRegex("action=\"([^\"]+)\"")]
    private static partial Regex FormAction();
}
