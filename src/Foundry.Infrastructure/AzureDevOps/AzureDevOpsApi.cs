using System.Text.Json.Nodes;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Http;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The exchanges Foundry has with the Azure DevOps REST API (version 7.1) at its configured base URL
/// (<c>https://dev.azure.com</c>, or an Azure DevOps Server's <c>https://server/tfs</c>, base path kept), each with
/// Foundry's token. The token only travels over HTTPS; plain HTTP is accepted on the loopback interface only (a simulated
/// Azure DevOps in a test container). Each exchange, body included, is bounded by the timeout and no lock is held while
/// waiting; no answer in time is <see cref="AzureDevOpsUnreachableException"/>. Each exchange asks Azure DevOps not to
/// redirect a refused token to its sign-in page (<c>X-TFS-FedAuthRedirect: Suppress</c>); a body that is not JSON is read
/// as none. The token never appears in a message.
/// </summary>
internal sealed class AzureDevOpsApi
{
    private const string Version = "api-version=7.1";

    private readonly ForgeHttp http;
    private readonly string @base;
    private readonly AzureDevOpsToken token;

    public AzureDevOpsApi(Uri api, TimeSpan timeout, AzureDevOpsToken token)
    {
        if (!ForgeHttp.Secure(api))
        {
            throw new ArgumentException("The Azure DevOps URL must use https, it receives Foundry's token: " + api.OriginalString);
        }
        http = new ForgeHttp(timeout);
        @base = ForgeHttp.Base(api);
        this.token = token;
        InTheCloud = api.IsLoopback || api.Host == "dev.azure.com";
    }

    /// <summary>Whether this is Azure DevOps Services, or its simulation on the loopback interface; an Azure DevOps Server otherwise.</summary>
    public bool InTheCloud { get; }

    public Task<AzureDevOpsAnswer> GetAsync(string path, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Get, path, null, cancellation);

    /// <summary>The list of the files of a repository, which Azure DevOps gives in one answer.</summary>
    public Task<AzureDevOpsAnswer> GetListingAsync(string path, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Get, path, null, cancellation, OutsideAnswer.LongestListing);

    public Task<AzureDevOpsAnswer> PostAsync(string path, JsonNode body, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Post, path, body, cancellation);

    public Task<AzureDevOpsAnswer> PatchAsync(string path, JsonNode body, CancellationToken cancellation) =>
        SendAsync(HttpMethod.Patch, path, body, cancellation);

    /// <summary>The very bytes of a file, whole; one longer than <see cref="OutsideAnswer.Longest"/> is no answer.</summary>
    public async Task<(AzureDevOpsAnswer Answer, byte[] Bytes)> GetBytesAsync(string path, CancellationToken cancellation) =>
        await GetBytesAsync(path, OutsideAnswer.Longest + 1, cancellation).ConfigureAwait(false) is { Bytes.Length: <= OutsideAnswer.Longest } read
            ? read
            : throw new AzureDevOpsUnreachableException("the file is longer than Foundry reads");

    /// <summary>The very bytes of a file (<c>Accept: application/octet-stream</c>), its first <paramref name="most"/> when it is longer, with an answer that tells how the read went and has no body.</summary>
    public async Task<(AzureDevOpsAnswer Answer, byte[] Bytes)> GetBytesAsync(string path, long most, CancellationToken cancellation)
    {
        using var request = Request(HttpMethod.Get, path, null, "application/octet-stream");
        try
        {
            var (status, bytes) = await http.SendForBytesAsync(request, most, cancellation).ConfigureAwait(false);
            return (new AzureDevOpsAnswer(status, JsonTree.Missing), bytes);
        }
        catch (Exception unreachable) when (ForgeHttp.Unanswered(unreachable) && !cancellation.IsCancellationRequested)
        {
            throw new AzureDevOpsUnreachableException(unreachable);
        }
    }

    private async Task<AzureDevOpsAnswer> SendAsync(HttpMethod method, string path, JsonNode? body, CancellationToken cancellation, int longest = OutsideAnswer.Longest)
    {
        using var request = Request(method, path, body, "application/json");
        try
        {
            var (status, text, _) = await http.SendAsync(request, cancellation, longest).ConfigureAwait(false);
            return new AzureDevOpsAnswer(status, Body(text));
        }
        catch (Exception unreachable) when (ForgeHttp.Unanswered(unreachable) && !cancellation.IsCancellationRequested)
        {
            throw new AzureDevOpsUnreachableException(unreachable);
        }
    }

    private HttpRequestMessage Request(HttpMethod method, string path, JsonNode? body, string accepted)
    {
        var separator = path.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        // A part of the API still in preview is asked by a version of its own.
        var versioned = path.Contains("api-version=", StringComparison.Ordinal) ? path : path + separator + Version;
        return ForgeHttp.Request(method, @base + versioned, Headers(accepted), body);
    }

    private KeyValuePair<string, string>[] Headers(string accepted) =>
    [
        new("Accept", accepted),
        new("Authorization", token.Authorization()),
        new("X-TFS-FedAuthRedirect", "Suppress"),
    ];

    /// <summary>The JSON body; none when there is no body or it is not JSON (a page).</summary>
    private static JsonTree Body(string text)
    {
        try
        {
            return string.IsNullOrWhiteSpace(text) ? JsonTree.Missing : JsonTree.Read(text);
        }
        catch (FormatException)
        {
            return JsonTree.Missing;
        }
    }
}
