using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// An OpenAI-compatible endpoint as an AI engine of the instance (E4.5), provider <c>openai</c>: enabled by the
/// instance's settings only, its base URL (<c>https://api.openai.com/v1</c>, or a local model's), its model and the file
/// of its key (a Kubernetes Secret, read again at each call so that a rotated key is taken). No team setting reaches it:
/// a team space names the provider, never where it is, so no team can send Foundry elsewhere.
/// <para>
/// Each question is one <c>POST &lt;url&gt;/chat/completions</c> with an <see cref="HttpClient"/> that follows no
/// redirect: the prompt of every engine (<see cref="AiPrompt"/>: the gaps' operation, path, name and schema, never a
/// value) as one user message, temperature 0. The key travels only over HTTPS (plain HTTP on the loopback interface only,
/// for a simulated endpoint); a URL with user information, a query or a fragment, a model that is not a model name or a
/// key file that is no regular file stops the start at once; one that holds no key stops it too, through
/// <see cref="CheckKeyAsync"/> (awaited at the start, within the timeout, never blocking), and each call reads the key
/// again within its deadline. At most <c>concurrentCalls</c> run at once, a question beyond them
/// answered nothing; each call, its body included, is bounded by the timeout and its body by
/// <see cref="LongestAnswer"/> bytes. An error status, a timeout, a body too long or not JSON, or a message without one
/// JSON object answers nothing: never an error. A key read that never ends (a mount that stops answering) is shared by
/// the calls that follow until it ends or the instance restarts: each of them answers nothing at its deadline. The model version is the answer's <c>model</c> when it is a model name,
/// the configured one otherwise. Neither the key, the prompt nor the answer is reported.
/// </para>
/// </summary>
public sealed partial class OpenAiCompatibleEngine : IAiEngineGateway, IDisposable
{
    internal const int LongestAnswer = 64 * 1024;
    internal const int LongestKey = 4 * 1024;
    internal static readonly AiProvider Provider = new("openai");

    // The text as it is (no \u003C for a marker of the prompt): the request stays readable by whoever logs or dispatches it.
    private static readonly JsonWriterOptions Unescaped = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly string[] Loopback = ["localhost", "127.0.0.1", "[::1]", "::1"];

    private readonly EnabledEngine engine;
    private readonly Uri completions;
    private readonly string? keyFile;
    private readonly TimeSpan timeout;
    private readonly Action<string> warn;
    private readonly HttpClient client;
    private readonly SemaphoreSlim calls;
    private readonly Func<string, Action<string>, string?> keyReader;
    private readonly Lock pendingGate = new();
    private Task<string?>? pendingKey;

    // Cancelled by Dispose, never disposed: it holds no resource a call could not do without (no wait handle is taken), and
    // a call that began just before the shutdown must still be able to link to it and to release the cap.
    private readonly CancellationTokenSource shutdown = new();

    /// <summary>The engine of this endpoint and model, with its key file if any, serving these team spaces; refused when the settings are not usable.</summary>
    /// <param name="url">The base URL of the endpoint (<c>foundry.ai.openai.url</c>).</param>
    /// <param name="model">The model asked (<c>foundry.ai.openai.model</c>).</param>
    /// <param name="keyFile">The file holding the key, if the endpoint needs one (<c>foundry.ai.openai.key-path</c>).</param>
    /// <param name="spaces">The team spaces it serves.</param>
    /// <param name="timeout">How long a call, its body included, may take.</param>
    /// <param name="concurrentCalls">How many calls run at once, at least one.</param>
    /// <param name="warn">Told why a call gave no answer, never what was asked nor answered; a warning on the standard error by default.</param>
    public OpenAiCompatibleEngine(Uri url, string? model, string? keyFile, EnabledSpaces spaces, TimeSpan timeout, int concurrentCalls, Action<string>? warn = null)
        : this(url, model, keyFile, spaces, timeout, concurrentCalls, warn, null)
    {
    }

    /// <summary>As the public one, reading the key with this reader (the tests' way to stand for a mount that stops answering).</summary>
    internal OpenAiCompatibleEngine(Uri url, string? model, string? keyFile, EnabledSpaces spaces, TimeSpan timeout, int concurrentCalls, Action<string>? warn, Func<string, Action<string>, string?>? keyReader)
    {
        this.keyReader = keyReader ?? Key;
        ArgumentNullException.ThrowIfNull(spaces);
        var checkedUrl = Checked(url, keyFile is not null);
        if (model is null || !ModelName().IsMatch(model))
        {
            throw new ArgumentException("foundry.ai.openai.model must name a model: " + model, nameof(model));
        }

        AiTimeouts.Check(timeout, "foundry.ai.openai.timeout");

        this.warn = warn ?? (message => Console.Error.WriteLine("WARNING " + message));
        this.keyFile = keyFile;
        if (keyFile is not null && !StoreFiles.IsRegularFile(keyFile))
        {
            throw new ArgumentException("foundry.ai.openai.key-path names no readable key: " + keyFile, nameof(keyFile));
        }

        engine = new EnabledEngine(Provider, model, spaces, new EngineConnection(checkedUrl.OriginalString, keyFile ?? string.Empty));
        completions = new Uri(checkedUrl.OriginalString.TrimEnd('/') + "/chat/completions", UriKind.Absolute);
        this.timeout = timeout;
        // No proxy: the instance's endpoint is reached directly, never through an environment proxy; connections are
        // renewed so that a moved endpoint is found again.
        client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = timeout, UseProxy = false, PooledConnectionLifetime = TimeSpan.FromMinutes(2) }) { Timeout = Timeout.InfiniteTimeSpan };
        calls = new SemaphoreSlim(Math.Max(1, concurrentCalls));
    }

    /// <summary>The seam of the tests: run between the check of the shutdown and the taking of a slot, where a shutdown may race.</summary>
    internal Action? AfterShutdownCheck { get; init; }

    public IReadOnlyList<EnabledEngine> Enabled() => [engine];

    /// <summary>
    /// The start check of the key file, awaited by the host at its start: the key is read within the engine's timeout and
    /// the shutdown; a key file that holds no key (blank, too long, several lines, not ASCII, unreadable) or that does not
    /// answer in time stops the start, naming the setting. An engine with no key file has nothing to check.
    /// </summary>
    /// <param name="cancellationToken">Ends the check, which is then cancelled.</param>
    public async Task CheckKeyAsync(CancellationToken cancellationToken)
    {
        if (keyFile is null)
        {
            return;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token, cancellationToken);
        deadline.CancelAfter(timeout);
        string? key;
        try
        {
            key = await KeyAsync(keyFile, deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && !shutdown.IsCancellationRequested)
        {
            warn("The OpenAI-compatible endpoint key file did not answer in time");
            key = null;
        }

        if (key is null)
        {
            throw NoKey(keyFile);
        }
    }

    private static ArgumentException NoKey(string keyFile) =>
        new("foundry.ai.openai.key-path names no readable key: " + keyFile, nameof(keyFile));

    /// <summary>
    /// The answer of the endpoint to this question; none for another provider, beyond the concurrent calls (without
    /// waiting), and for every failure; a call the caller cancels is cancelled, a call the shutdown stops answers none.
    /// </summary>
    public async ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (cancellationToken != shutdown.Token)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        if (!Provider.Equals(question.Provider) || shutdown.IsCancellationRequested)
        {
            return null;
        }

        AfterShutdownCheck?.Invoke();

        if (!TakeSlot())
        {
            if (shutdown.IsCancellationRequested)
            {
                return null;
            }

            warn("The OpenAI-compatible endpoint is already called as many times as allowed: the gaps of this generation stay without AI value");
            return null;
        }

        try
        {
            return await AskAsync(question, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            calls.Release();
        }
    }

    /// <summary>A slot, without waiting: a shutdown that races the check takes none (the caller then answers none), never throws.</summary>
    private bool TakeSlot()
    {
        try
        {
            return calls.Wait(0, shutdown.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Ends the calls in flight, which answer none, and closes the connections; a question asked afterwards answers none.
    /// The cap is not disposed: a call ending after the shutdown still releases it.
    /// </summary>
    public void Dispose()
    {
        shutdown.Cancel();
        client.Dispose();
    }

    private async Task<AiAnswer?> AskAsync(AiQuestion question, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token, cancellation);
        deadline.CancelAfter(timeout);
        try
        {
            using var request = await RequestAsync(question, deadline.Token).ConfigureAwait(false);
            if (request is null)
            {
                return null;
            }

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            var body = await BoundedBody.ReadAsync(response, LongestAnswer, deadline.Token).ConfigureAwait(false);
            if (body is null)
            {
                return Failed("answered " + (int)response.StatusCode + " or too long a body");
            }

            return Answer(body, question);
        }
        catch (Exception stopped) when (shutdown.IsCancellationRequested && !StoreFiles.IsFatal(stopped))
        {
            return Failed("was stopped by the shutdown");
        }
        catch (Exception cancelled) when (cancellation.IsCancellationRequested && !shutdown.IsCancellationRequested && !StoreFiles.IsFatal(cancelled))
        {
            cancellation.ThrowIfCancellationRequested();
            throw;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return Failed("did not answer in time");
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or IOException or InvalidOperationException)
        {
            return Failed("could not be reached");
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            return Failed("answered something unreadable (" + unreadable.GetType().Name + ")");
        }
    }

    private async Task<HttpRequestMessage?> RequestAsync(AiQuestion question, CancellationToken deadline)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, completions) { Content = Body(question) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (keyFile is null)
        {
            return request;
        }

        if (await KeyAsync(keyFile, deadline).ConfigureAwait(false) is not { } key)
        {
            request.Dispose();
            return null;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return request;
    }

    private ByteArrayContent Body(AiQuestion question)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, Unescaped))
        {
            writer.WriteStartObject();
            writer.WriteString("model", engine.Model);
            writer.WriteNumber("temperature", 0);
            writer.WriteStartArray("messages");
            writer.WriteStartObject();
            writer.WriteString("role", "user");
            writer.WriteString("content", AiPrompt.Of(question));
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        var content = new ByteArrayContent(stream.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return content;
    }

    /// <summary>The values of the first JSON object of the first choice's message, and the model version that answered.</summary>
    private AiAnswer? Answer(byte[] body, AiQuestion question)
    {
        using var response = AiAnswerText.JsonObject(Encoding.UTF8.GetString(body));
        if (response is not null
            && Member(response.RootElement, "choices") is { ValueKind: JsonValueKind.Array } choices && choices.GetArrayLength() > 0
            && Member(choices[0], "message") is { } message
            && Member(message, "content") is { ValueKind: JsonValueKind.String } content
            && AiAnswerText.JsonObject(content.GetString()!) is { } values)
        {
            using (values)
            {
                return new AiAnswer(ModelOf(response.RootElement), AiAnswerText.Replies(values.RootElement, question.Fields.Count));
            }
        }

        warn("The OpenAI-compatible endpoint answered no JSON object: the gaps of this generation stay without AI value");
        return null;
    }

    private string ModelOf(JsonElement response) =>
        Member(response, "model") is { ValueKind: JsonValueKind.String } named && named.GetString() is { } name && ModelName().IsMatch(name) ? name : engine.Model;

    private static JsonElement? Member(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    private AiAnswer? Failed(string reason)
    {
        warn("The OpenAI-compatible endpoint " + reason + ": the gaps of this generation stay without AI value");
        return null;
    }

    /// <summary>
    /// The key of the file, read now; none when it cannot be read. The file is read only when it is a regular file (a
    /// link to one is followed: a mounted Secret is one): a named pipe waits in <c>open(2)</c> for a writer and a device
    /// or a pipe held by a writer never ends, and neither may hold the start check or a call slot. What the check cannot foresee (a
    /// file swapped meanwhile, a mount that stops answering) is read on a thread of its own, awaited no longer than
    /// the deadline: the call ends there, and the thread is let go.
    /// </summary>
    private async Task<string?> KeyAsync(string file, CancellationToken deadline)
    {
        Task<string?> reading;
        lock (pendingGate)
        {
            // One read at a time: while one has not ended (a mount that stops answering), the calls wait on it within their
            // own deadline, so that a hung mount costs one thread, not one per call.
            pendingKey = reading = pendingKey is { IsCompleted: false } running ? running : Task.Run(() => keyReader(file, warn), shutdown.Token);
        }

        return await reading.WaitAsync(deadline).ConfigureAwait(false);
    }

    private static string? Key(string file, Action<string> warn)
    {
        try
        {
            // Never open what is no regular file: a regular file keeping a key has a length. A pipe, a device and a
            // socket report none (whatever a pipe holds), a folder is no file, and a link is followed to its target.
            if (!StoreFiles.IsRegularFile(file))
            {
                warn("The OpenAI-compatible endpoint key file is not a regular file with a key: the gaps of this generation stay without AI value");
                return null;
            }

            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            // The length may have changed since: read one byte beyond the bound at most.
            var buffer = new byte[LongestKey + 1];
            var read = 0;
            while (read < buffer.Length && stream.Read(buffer, read, buffer.Length - read) is var count and > 0)
            {
                read += count;
            }

            if (read > LongestKey)
            {
                warn("The OpenAI-compatible endpoint key file is too long: the gaps of this generation stay without AI value");
                return null;
            }

            var key = Encoding.UTF8.GetString(buffer, 0, read).Trim();
            if (key.Length > 0 && key.All(character => character is > ' ' and < (char)127))
            {
                return key;
            }

            warn("The OpenAI-compatible endpoint key file holds no key (blank, several words or not ASCII): the gaps of this generation stay without AI value");
            return null;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            warn("The OpenAI-compatible endpoint key file cannot be read: the gaps of this generation stay without AI value");
            return null;
        }
    }

    /// <summary>The base URL, an absolute http or https URL without user information, query nor fragment; plain HTTP with a key only on the loopback interface.</summary>
    private static Uri Checked(Uri? url, bool keyed)
    {
        if (url is null || !url.IsAbsoluteUri || url.Host.Length == 0 || url.UserInfo.Length > 0 || url.Query.Length > 0 || url.Fragment.Length > 0)
        {
            throw new ArgumentException("foundry.ai.openai.url must be an http or https URL without user, query nor fragment", nameof(url));
        }

        var https = url.Scheme == Uri.UriSchemeHttps;
        var http = url.Scheme == Uri.UriSchemeHttp;
        if (!https && !(http && (!keyed || Loopback.Contains(url.Host, StringComparer.OrdinalIgnoreCase))))
        {
            throw new ArgumentException("foundry.ai.openai.url must use https, it receives the key: " + url, nameof(url));
        }

        return url;
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._:/-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModelName();
}
