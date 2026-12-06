using System.Text.Json.Nodes;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Microcks;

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
    }

    /// <summary>A query parameter's value, encoded.</summary>
    public static string Encoded(string value) => JavaUrlEncoder.Encode(value);

    public AzureDevOpsAnswer Get(string path) => Send(HttpMethod.Get, path, null);

    public AzureDevOpsAnswer Post(string path, JsonNode body) => Send(HttpMethod.Post, path, body);

    public AzureDevOpsAnswer Patch(string path, JsonNode body) => Send(HttpMethod.Patch, path, body);

    private AzureDevOpsAnswer Send(HttpMethod method, string path, JsonNode? body)
    {
        var separator = path.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        using var request = ForgeHttp.Request(method, @base + path + separator + Version, Headers(), body);
        try
        {
            var (status, text) = http.Send(request);
            return new AzureDevOpsAnswer(status, Body(text));
        }
        catch (Exception unreachable) when (ForgeHttp.Unanswered(unreachable))
        {
            throw new AzureDevOpsUnreachableException(unreachable);
        }
    }

    private KeyValuePair<string, string>[] Headers() =>
    [
        new("Accept", "application/json"),
        new("Authorization", token.Authorization()),
        new("X-TFS-FedAuthRedirect", "Suppress"),
    ];

    /// <summary>The JSON body; none when there is no body or it is not JSON (a page).</summary>
    private static JsonTree Body(string text)
    {
        try
        {
            return PlainText.IsBlank(text) ? JsonTree.Missing : JsonTree.Read(text);
        }
        catch (FormatException)
        {
            return JsonTree.Missing;
        }
    }
}
