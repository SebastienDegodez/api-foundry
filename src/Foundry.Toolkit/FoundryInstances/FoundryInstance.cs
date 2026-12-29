using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Toolkit.JsonTrees;
using Foundry.Toolkit.Addresses;

namespace Foundry.Toolkit.FoundryInstances;

/// <summary>
/// The HTTP resources of a shared Foundry instance, as <c>foundry review</c> calls them (E5.4): proposals live in that
/// instance, so the command line decides on them through the same resources, hence the same commands, as the Review screen.
/// Each exchange carries the person's bearer token, when given, the team space they work in (<c>Foundry-Team-Space</c>) and
/// their language (<c>Accept-Language</c>), so that a refusal comes back in it. The token only travels over HTTPS; plain HTTP
/// is accepted on the loopback interface only. Each exchange is bounded by the timeout; no answer in time is
/// <see cref="FoundryUnreachableException"/>, an answer outside 2xx is <see cref="FoundryRefusedException"/>. The token never
/// appears in a message. Answers are read as a lenient tree (<see cref="JsonTree"/>), so that a missing or mistyped field is
/// empty, never an error.
/// </summary>
public sealed class FoundryInstance : IDisposable
{
    private static readonly string[] Loopback = ["localhost", "127.0.0.1", "[::1]", "::1"];
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private const string PullRequestDescription = "/pull-request-description";

    private readonly HttpClient client;
    private readonly string baseAddress;
    private readonly Dictionary<string, string> headers;

    private FoundryInstance(string address, Dictionary<string, string> headers)
    {
        // A redirect is not followed: a 3xx is a refusal.
        client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, RequestHeaderEncodingSelector = (_, _) => Encoding.Latin1, ConnectTimeout = Timeout }) { Timeout = Timeout };
        baseAddress = address.TrimEnd('/');
        this.headers = headers;
    }

    /// <summary>
    /// The instance at this address (<c>https://foundry.example.com/</c>, base path kept, an absolute http or https address
    /// with a host as <see cref="HttpAddresses"/> reads it), called as the person holding this token, in this team space and
    /// language; a token over plain HTTP outside the loopback interface is refused before anything is sent
    /// (<see cref="ArgumentException"/>).
    /// </summary>
    public static FoundryInstance At(string address, string? token, string? teamSpace, string language)
    {
        var (scheme, host) = HttpAddresses.Parts(address) ?? throw new ArgumentException("Not an http or https address: " + address, nameof(address));
        if (token is not null && !Secure(scheme, host))
        {
            throw new ArgumentException("The Foundry URL must use https, it receives your token: " + address, nameof(address));
        }
        if (token is not null && token.Any(Refused))
        {
            throw new FoundryHeaderRefusedException("token");
        }
        if (teamSpace is not null && teamSpace.Any(Refused))
        {
            throw new FoundryHeaderRefusedException("team space");
        }
        var headers = new Dictionary<string, string> { ["Accept-Language"] = language };
        if (token is not null)
        {
            headers["Authorization"] = "Bearer " + token;
        }
        if (teamSpace is not null)
        {
            headers["Foundry-Team-Space"] = teamSpace;
        }
        return new FoundryInstance(address, headers);
    }

    /// <summary>Whether nobody on the way reads nor writes what is exchanged with this address: https, or the loopback interface.</summary>
    public static bool IsSecure(string address) => HttpAddresses.Parts(address) is var (scheme, host) && Secure(scheme, host);

    /// <summary>The proposal, as the Review screen reads it.</summary>
    public JsonTree Proposal(string proposalId) => Json(Send(Get(ProposalPath(proposalId, string.Empty))));

    /// <summary>Takes a decision on an item: <c>accept</c>, <c>reject</c> or <c>correct</c>, with its JSON body; answers the proposal after it.</summary>
    public JsonTree Decide(string proposalId, string decision, IReadOnlyList<KeyValuePair<string, string>> body) =>
        Json(Send(Posted(ProposalPath(proposalId, "/items/" + decision), body)));

    /// <summary>Approves the proposal; answers it once approved.</summary>
    public JsonTree Approve(string proposalId) => Json(Send(Post(ProposalPath(proposalId, "/approval"), null)));

    /// <summary>The ZIP archive of an approved proposal.</summary>
    public byte[] Archive(string proposalId) =>
        Send(Get(ProposalPath(proposalId, "/archive"), "application/zip, application/json")).Body;

    /// <summary>The delivery preview: files, their diff and the changes.</summary>
    public JsonTree Preview(string proposalId) => Json(Send(Get(ProposalPath(proposalId, "/preview"))));

    /// <summary>The verdict of the checks of E1.10 on the proposal.</summary>
    public JsonTree Checks(string proposalId) => Json(Send(Get(ProposalPath(proposalId, "/checks"))));

    /// <summary>Whether the team allows the automatic merge of its pull requests, and where the one of this proposal stands (E4.3).</summary>
    public JsonTree AutomaticMerge(string proposalId) => Json(Send(Get(ProposalPath(proposalId, "/automatic-merge"))));

    /// <summary>The pull request description of the proposal.</summary>
    public JsonTree Description(string proposalId) => Json(Send(Get(ProposalPath(proposalId, PullRequestDescription))));

    /// <summary>Replaces the pull request description; answers it once saved.</summary>
    public JsonTree Describe(string proposalId, string title, string body)
    {
        var text = Object([new("title", title), new("body", body)]);
        var request = Request(HttpMethod.Put, ProposalPath(proposalId, PullRequestDescription), "application/json");
        request.Content = Content(Encoding.UTF8.GetBytes(text), "application/json");
        return Json(Send(request));
    }

    /// <summary>Opens the pull request of the proposal onto this base branch of this repository, on its forge (E1.5); answers its address and its branch.</summary>
    public JsonTree OpenPullRequest(string proposalId, string forge, string repository, string @base) =>
        Json(Send(Posted(ProposalPath(proposalId, "/pull-request"), [new("forge", forge), new("repository", repository), new("base", @base)])));

    /// <summary>Imports a HAR file into the traffic of the team space (E2.17).</summary>
    public JsonTree ImportHar(byte[] har)
    {
        var request = Request(HttpMethod.Post, "/api/traffic/har", "application/json");
        request.Content = Content(har, "application/json");
        return Json(Send(request));
    }

    /// <summary>The field-level divergences between the contracts of the team space and their traffic (E2.9, E2.11).</summary>
    public JsonTree Divergences() => Json(Send(Get("/api/traffic/divergences")));

    /// <summary>
    /// The Arazzo workflows the traffic of the team space gives for this contract, previewed with their checks (E3.1); the
    /// default correlation header when none is named.
    /// </summary>
    public JsonTree TrafficWorkflows(SentFile contract, string? header) =>
        Json(Send(Multipart("/api/workflows/traffic", WorkflowParts(contract, header), "application/json")));

    /// <summary>The file of one previewed workflow, rebuilt from the same inputs (E3.1).</summary>
    public string TrafficWorkflowFile(SentFile contract, string? header, string workflow, string previewed)
    {
        var parts = WorkflowParts(contract, header);
        parts.Add(("workflow", Part.Text(workflow)));
        parts.Add(("previewed", Part.Text(previewed)));
        return Text(Send(Multipart("/api/workflows/traffic/file", parts, "application/yaml, application/json")));
    }

    /// <summary>The examples of the steps of an existing Arazzo document (E3.8), with the proposal of the new ones when one is submitted.</summary>
    public JsonTree ArazzoExamples(SentFile contract, SentFile arazzo)
    {
        List<(string, Part)> parts = [("contract", Part.File(contract)), ("arazzo", Part.File(arazzo))];
        return Json(Send(Multipart("/api/workflows/arazzo-examples", parts, "application/json")));
    }

    /// <summary>The corrected version of an audited contract, previewed (E1.9, E1.15).</summary>
    public JsonTree Correction(string contract) => Json(Send(Get("/api/audits/correction?contract=" + Encoded(contract))));

    /// <summary>Opens the pull request of the corrected contract, holding the patch whose preview had this digest (E1.15).</summary>
    public JsonTree OpenCorrection(string contract, string digest) =>
        Json(Send(Post("/api/audits/correction/pull-request?contract=" + Encoded(contract) + "&digest=" + Encoded(digest), null)));

    /// <summary>The asynchronous form of <see cref="Proposal"/>: the same exchange, the token cancels it.</summary>
    public async Task<JsonTree> ProposalAsync(string proposalId, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ProposalPath(proposalId, string.Empty)), cancellation));

    /// <summary>The asynchronous form of <see cref="Decide"/>.</summary>
    public async Task<JsonTree> DecideAsync(string proposalId, string decision, IReadOnlyList<KeyValuePair<string, string>> body, CancellationToken cancellation) =>
        Json(await SendAsync(Posted(ProposalPath(proposalId, "/items/" + decision), body), cancellation));

    /// <summary>The asynchronous form of <see cref="Approve"/>.</summary>
    public async Task<JsonTree> ApproveAsync(string proposalId, CancellationToken cancellation) =>
        Json(await SendAsync(Post(ProposalPath(proposalId, "/approval"), null), cancellation));

    /// <summary>The asynchronous form of <see cref="Archive"/>.</summary>
    public async Task<byte[]> ArchiveAsync(string proposalId, CancellationToken cancellation) =>
        (await SendAsync(Get(ProposalPath(proposalId, "/archive"), "application/zip, application/json"), cancellation)).Body;

    /// <summary>The asynchronous form of <see cref="Preview"/>.</summary>
    public async Task<JsonTree> PreviewAsync(string proposalId, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ProposalPath(proposalId, "/preview")), cancellation));

    /// <summary>The asynchronous form of <see cref="Checks"/>.</summary>
    public async Task<JsonTree> ChecksAsync(string proposalId, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ProposalPath(proposalId, "/checks")), cancellation));

    /// <summary>The asynchronous form of <see cref="AutomaticMerge"/>.</summary>
    public async Task<JsonTree> AutomaticMergeAsync(string proposalId, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ProposalPath(proposalId, "/automatic-merge")), cancellation));

    /// <summary>The asynchronous form of <see cref="Description"/>.</summary>
    public async Task<JsonTree> DescriptionAsync(string proposalId, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ProposalPath(proposalId, PullRequestDescription)), cancellation));

    /// <summary>The asynchronous form of <see cref="Describe"/>.</summary>
    public async Task<JsonTree> DescribeAsync(string proposalId, string title, string body, CancellationToken cancellation)
    {
        var text = Object([new("title", title), new("body", body)]);
        var request = Request(HttpMethod.Put, ProposalPath(proposalId, PullRequestDescription), "application/json");
        request.Content = Content(Encoding.UTF8.GetBytes(text), "application/json");
        return Json(await SendAsync(request, cancellation));
    }

    /// <summary>The asynchronous form of <see cref="OpenPullRequest"/>.</summary>
    public async Task<JsonTree> OpenPullRequestAsync(string proposalId, string forge, string repository, string @base, CancellationToken cancellation) =>
        Json(await SendAsync(Posted(ProposalPath(proposalId, "/pull-request"), [new("forge", forge), new("repository", repository), new("base", @base)]), cancellation));

    /// <summary>The asynchronous form of <see cref="ImportHar"/>.</summary>
    public async Task<JsonTree> ImportHarAsync(byte[] har, CancellationToken cancellation)
    {
        var request = Request(HttpMethod.Post, "/api/traffic/har", "application/json");
        request.Content = Content(har, "application/json");
        return Json(await SendAsync(request, cancellation));
    }

    /// <summary>The asynchronous form of <see cref="Divergences"/>.</summary>
    public async Task<JsonTree> DivergencesAsync(CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/traffic/divergences"), cancellation));

    /// <summary>The asynchronous form of <see cref="TrafficWorkflows"/>.</summary>
    public async Task<JsonTree> TrafficWorkflowsAsync(SentFile contract, string? header, CancellationToken cancellation) =>
        Json(await SendAsync(Multipart("/api/workflows/traffic", WorkflowParts(contract, header), "application/json"), cancellation));

    /// <summary>The asynchronous form of <see cref="TrafficWorkflowFile"/>.</summary>
    public async Task<string> TrafficWorkflowFileAsync(SentFile contract, string? header, string workflow, string previewed, CancellationToken cancellation)
    {
        var parts = WorkflowParts(contract, header);
        parts.Add(("workflow", Part.Text(workflow)));
        parts.Add(("previewed", Part.Text(previewed)));
        return Text(await SendAsync(Multipart("/api/workflows/traffic/file", parts, "application/yaml, application/json"), cancellation));
    }

    /// <summary>The asynchronous form of <see cref="ArazzoExamples"/>.</summary>
    public async Task<JsonTree> ArazzoExamplesAsync(SentFile contract, SentFile arazzo, CancellationToken cancellation)
    {
        List<(string, Part)> parts = [("contract", Part.File(contract)), ("arazzo", Part.File(arazzo))];
        return Json(await SendAsync(Multipart("/api/workflows/arazzo-examples", parts, "application/json"), cancellation));
    }

    /// <summary>The asynchronous form of <see cref="Correction"/>.</summary>
    public async Task<JsonTree> CorrectionAsync(string contract, CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/audits/correction?contract=" + Encoded(contract)), cancellation));

    /// <summary>The asynchronous form of <see cref="OpenCorrection"/>.</summary>
    public async Task<JsonTree> OpenCorrectionAsync(string contract, string digest, CancellationToken cancellation) =>
        Json(await SendAsync(Post("/api/audits/correction/pull-request?contract=" + Encoded(contract) + "&digest=" + Encoded(digest), null), cancellation));

    /// <summary>
    /// The contract of an API as the catalogue serves it to the person, in force or at the version given, its only server
    /// the mock of the API (FR-401, EP-004-S02, EP-004-S04): <c>{ name, version, content }</c>.
    /// </summary>
    public async Task<JsonTree> ClientContractAsync(string api, string? version, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ClientContractPath("/api/portal/apis/", api, version)), cancellation));

    /// <summary>The generator of the typed clients and the languages the instance offers, as the « SDK » tab reads them (FR-411): <c>{ generator, version, languages }</c>.</summary>
    public async Task<JsonTree> ClientGeneratorAsync(CancellationToken cancellation) => Json(await SendAsync(Get("/api/portal/client-generator"), cancellation));

    /// <summary>The same, as « Vos outils » reads them for a person of a partner company (FR-607).</summary>
    public async Task<JsonTree> PartnerClientGeneratorAsync(CancellationToken cancellation) => Json(await SendAsync(Get("/api/partner/client-generator"), cancellation));

    /// <summary>
    /// The contract of an API open to the partner company of the person, in the same form, its only server the mock of that
    /// company (FR-601, EP-006-S10).
    /// </summary>
    public async Task<JsonTree> PartnerClientContractAsync(string api, string? version, CancellationToken cancellation) =>
        Json(await SendAsync(Get(ClientContractPath("/api/partner/apis/", api, version)), cancellation));

    /// <summary>Which contract Foundry imported for the SDK of an API in a language (EP-007): the last one, or the one of this repository at this commit; and every guide of it, whose list comes by pages.</summary>
    public Task<(JsonTree Contract, IReadOnlyList<JsonTree> Guides)> SdkContractAsync((string Api, string Language) sdk, string? repository, string? commit, CancellationToken cancellation) =>
        EveryPageAsync(SdkContractPath(sdk) + (repository is null || commit is null ? string.Empty : "?repository=" + Encoded(repository) + "&commit=" + Encoded(commit)), "guides", cancellation);

    /// <summary>The bytes of the contract of this repository at this commit, as git holds them (EP-007).</summary>
    public async Task<byte[]> SdkContractFileAsync((string Api, string Language) sdk, string repository, string commit, CancellationToken cancellation) =>
        (await SendAsync(Get(SdkContractPath(sdk) + "/" + Encoded(commit) + "?repository=" + Encoded(repository), "*/*"), cancellation)).Body;

    /// <summary>The page « Changements » of an API on the portal of this instance, as a person opens it; never the credentials an address may hold.</summary>
    public string ChangesPageOf(string api) =>
        new Uri(baseAddress).GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped).TrimEnd('/').Replace("(", "%28", StringComparison.Ordinal).Replace(")", "%29", StringComparison.Ordinal)
        + "/#changes/" + Encoded(api);

    private static string ClientContractPath(string apis, string api, string? version) =>
        apis + Encoded(api) + "/client-contract" + (version is null ? string.Empty : "?version=" + Encoded(version));

    private static string SdkContractPath((string Api, string Language) sdk) =>
        "/api/portal/apis/" + Encoded(sdk.Api) + "/sdk-repositories/" + Encoded(sdk.Language) + "/contract";

    /// <summary>
    /// The page of an operation of an API, by its <c>operationId</c>, as the catalogue serves it to the person (FR-103, FR-501):
    /// the owner of the API, the address of its mock, and the operation with the fields of its request.
    /// </summary>
    public async Task<JsonTree> ApiOperationAsync(string api, string operation, CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/portal/apis/" + Encoded(api) + "/operations/" + Encoded(operation)), cancellation));

    /// <summary>The recette address the owner team of an API declared in the catalogue (FR-502).</summary>
    public async Task<JsonTree> ApiRecetteAsync(string api, CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/portal/apis/" + Encoded(api) + "/recette"), cancellation));

    /// <summary>
    /// The internal view of the catalogue, as this instance serves it to the person (FR-101, FR-501), in this scope: the APIs of
    /// their team spaces (<c>mine</c>), those no team owns (<c>common</c>) or every one (<c>all</c>).
    /// </summary>
    public async Task<JsonTree> CatalogueAsync(string scope, CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/portal/catalogue?scope=" + Encoded(scope)), cancellation));

    /// <summary>The status of the contract of every API whose points the person may read, for the agents and for the humans.</summary>
    public async Task<IReadOnlyList<JsonTree>> ContractScoresAsync(CancellationToken cancellation) =>
        (await EveryPageAsync("/api/portal/scores", "scores", cancellation)).Rows;

    /// <summary>The page of an API, in the version in force: its owner and its operations, by group, with the names of their fields (FR-103, FR-501).</summary>
    public async Task<JsonTree> ApiOperationsAsync(string api, CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/portal/apis/" + Encoded(api) + "/operations"), cancellation));

    /// <summary>The « Changements » page of an API: the comparisons of its versions the portal keeps, each change with its verdict (FR-301, FR-505); a page of them, the first when 1.</summary>
    public async Task<JsonTree> ApiChangesAsync(string api, int page, CancellationToken cancellation) =>
        Json(await SendAsync(Get("/api/portal/apis/" + Encoded(api) + "/changes" + (page > 1 ? "?page=" + page.ToString(CultureInfo.InvariantCulture) : string.Empty)), cancellation));

    /// <summary>
    /// The first page of a list that comes by pages, and the rows of every page, in their order. An instance older than the pages gives
    /// the whole list at once. A page without row ends the list, whatever total it tells.
    /// </summary>
    private async Task<(JsonTree First, IReadOnlyList<JsonTree> Rows)> EveryPageAsync(string path, string list, CancellationToken cancellation)
    {
        var first = Json(await SendAsync(Get(path), cancellation));
        List<JsonTree> rows = [.. first.Path(list).Elements()];
        var (total, read) = (first.Path("page").Path("total").AsInt(0), rows.Count);
        for (var number = 2; read > 0 && rows.Count < total; number++)
        {
            var next = Json(await SendAsync(Get(path + (path.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "page=" + number.ToString(CultureInfo.InvariantCulture)), cancellation));
            read = rows.Count;
            rows.AddRange(next.Path(list).Elements());
            read = rows.Count - read;
        }

        return (first, rows);
    }

    public void Dispose() => client.Dispose();

    /// <summary>A character refused in a header value: below 0x20 but the tab, 0x7F, or outside Latin-1 (the headers are sent as Latin-1).</summary>
    private static bool Refused(char character) => (character < ' ' && character != '\t') || character == '\u007F' || character > '\u00FF';

    private static bool Secure(string scheme, string host) =>
        string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase)
        || (string.Equals(scheme, "http", StringComparison.OrdinalIgnoreCase) && Loopback.Contains(host, StringComparer.Ordinal));

    private static List<(string Name, Part Part)> WorkflowParts(SentFile contract, string? header) =>
        [("contract", Part.File(contract)), ("header", Part.Text(header ?? string.Empty)), ("traceFallback", Part.Text("true"))];

    private HttpRequestMessage Multipart(string path, List<(string Name, Part Part)> parts, string accept)
    {
        var boundary = "foundry-" + Guid.NewGuid();
        using var body = new MemoryStream();
        parts.ForEach(part => part.Part.WriteTo(body, boundary, part.Name));
        body.Write(Encoding.UTF8.GetBytes("--" + boundary + "--\r\n"));
        var request = Request(HttpMethod.Post, path, accept);
        request.Content = Content(body.ToArray(), "multipart/form-data; boundary=" + boundary);
        return request;
    }

    /// <summary>One part of a multipart body: a field's text, or a file with its name.</summary>
    private sealed record Part(string? Filename, byte[] Content)
    {
        public static Part Text(string value) => new(null, Encoding.UTF8.GetBytes(value));

        public static Part File(SentFile file) => new(file.Name, file.Content);

        public void WriteTo(MemoryStream body, string boundary, string name)
        {
            var head = new StringBuilder("--").Append(boundary).Append("\r\n").Append("Content-Disposition: form-data; name=\"").Append(name).Append('"');
            if (Filename is not null)
            {
                head.Append("; filename=\"").Append(Filename.Replace("\"", string.Empty, StringComparison.Ordinal).Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal))
                    .Append("\"\r\n").Append("Content-Type: application/octet-stream");
            }
            head.Append("\r\n\r\n");
            body.Write(Encoding.UTF8.GetBytes(head.ToString()));
            body.Write(Content);
            body.Write("\r\n"u8);
        }
    }

    private static string ProposalPath(string proposalId, string suffix) => "/api/proposals/" + Encoded(proposalId) + suffix;

    /// <summary><c>URLEncoder.encode</c> with a space written <c>%20</c>.</summary>
    private static string Encoded(string value) => Uri.EscapeDataString(value);

    private HttpRequestMessage Get(string path, string accept = "application/json") => Request(HttpMethod.Get, path, accept);

    private HttpRequestMessage Post(string path, string? json)
    {
        var request = Request(HttpMethod.Post, path, "application/json");
        if (json is not null)
        {
            request.Content = Content(Encoding.UTF8.GetBytes(json), "application/json");
        }
        return request;
    }

    private HttpRequestMessage Posted(string path, IReadOnlyList<KeyValuePair<string, string>> body) => Post(path, Object(body));

    private static string Object(IReadOnlyList<KeyValuePair<string, string>> members)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            members.ToList().ForEach(member => writer.WriteString(member.Key, member.Value));
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static ByteArrayContent Content(byte[] bytes, string contentType)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.TryAddWithoutValidation("Content-Type", contentType);
        return content;
    }

    private HttpRequestMessage Request(HttpMethod method, string path, string accept)
    {
        var request = new HttpRequestMessage(method, baseAddress + path);
        request.Headers.TryAddWithoutValidation("Accept", accept);
        headers.ToList().ForEach(header => request.Headers.TryAddWithoutValidation(header.Key, header.Value));
        return request;
    }

    private Answer Send(HttpRequestMessage request)
    {
        try
        {
            using var response = client.Send(request, HttpCompletionOption.ResponseContentRead);
            using var stream = response.Content.ReadAsStream();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var answer = new Answer((int)response.StatusCode, buffer.ToArray());
            return answer.Status is < 200 or >= 300 ? throw Refused(answer) : answer;
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or TaskCanceledException or OperationCanceledException or IOException or InvalidOperationException or NotSupportedException)
        {
            throw new FoundryUnreachableException(baseAddress, unreachable);
        }
        finally
        {
            request.Dispose();
        }
    }

    /// <summary>The asynchronous form of <see cref="Send"/>: the caller's token cancels the exchange, the client timeout still bounds it.</summary>
    private async Task<Answer> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
    {
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellation);
            var answer = new Answer((int)response.StatusCode, await response.Content.ReadAsByteArrayAsync(cancellation));
            return answer.Status is < 200 or >= 300 ? throw Refused(answer) : answer;
        }
        catch (Exception unreachable) when ((unreachable is HttpRequestException or TaskCanceledException or OperationCanceledException or IOException or InvalidOperationException or NotSupportedException) && !cancellation.IsCancellationRequested)
        {
            throw new FoundryUnreachableException(baseAddress, unreachable);
        }
        finally
        {
            request.Dispose();
        }
    }

    private static FoundryRefusedException Refused(Answer answer)
    {
        var refusal = Read(Encoding.UTF8.GetString(answer.Body));
        return new FoundryRefusedException(answer.Status, refusal.Path("reason").AsText(string.Empty), refusal.Path("detail").AsText(string.Empty));
    }

    private static string Text(Answer answer) => Encoding.UTF8.GetString(answer.Body);

    private static JsonTree Json(Answer answer) => Read(Text(answer));

    /// <summary>The JSON body; none when there is no body or it is not JSON (a page).</summary>
    private static JsonTree Read(string text)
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

    private sealed record Answer(int Status, byte[] Body);
}
