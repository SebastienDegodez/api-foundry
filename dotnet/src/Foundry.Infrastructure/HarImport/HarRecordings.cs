using System.Globalization;
using System.Text;
using System.Text.Json;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Shared.Json;
using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.Infrastructure.HarImport;

/// <summary>
/// Reads a HAR 1.2 file as browsers export it (E2.17). Anti-Corruption Layer: each entry of <c>log.entries</c> a
/// <see cref="RecordedCall"/>, the host of its URL and an <see cref="Exchange"/> of the same model as an OTLP span gives:
/// method, the path and query of its URL as recorded, status, headers (names lower-cased, a repeated header joined by
/// <c>", "</c>, HTTP/2 pseudo-headers left out), the request's <c>postData.text</c> and the response's
/// <c>content.text</c>, decoded first when its <c>encoding</c> is <c>base64</c>. An entry that is no HTTP call (no
/// absolute <c>http</c> or <c>https</c> URL, a status outside 100–599, as a request the browser cancelled) is ignored and
/// counted. A body longer than its bound, or not UTF-8 once decoded, is left out, a base64 body before it is decoded.
/// Untrusted input (§11 Innocuité): walked token by token (<see cref="HarJson"/>, the constraints the Java reader gave
/// Jackson's streaming parser), nesting at most <see cref="MostNesting"/> deep, a value at most
/// <see cref="MostValueCharacters"/> characters, at most <see cref="MostTokens"/> tokens: of each entry only the fields an
/// exchange needs are read, every other value skipped unread, at most <see cref="MostHeaders"/> headers a message (the
/// others skipped), so that no entry is ever held as a tree. A field it reads, met twice in one object (two
/// <c>headers</c> of one request), is <see cref="RecordingFieldRepeatedException"/>; the headers of a message hold at most
/// <see cref="MostValueCharacters"/> characters, beyond, <see cref="RecordingTooLargeException"/>. At most the entries
/// given, beyond, <see cref="RecordingTooLargeException"/>; what is not a HAR, <see cref="RecordingNotReadableException"/>,
/// whose message never quotes the file. The caller bounds the bytes. Port of the Java <c>HarRecordings</c>.
/// </summary>
/// <param name="entryLimit">At most that many entries.</param>
/// <param name="bodyLimit">Each body at most that many characters.</param>
public sealed class HarRecordings(int entryLimit, int bodyLimit) : IRecordingReaderGateway
{
    internal const int MostNesting = HarJson.MostNesting;
    internal const int MostValueCharacters = HarJson.MostValueCharacters;
    internal const long MostTokens = HarJson.MostTokens;
    internal const int MostHeaders = 512;
    private const string Base64 = "base64";
    private const string Joined = ", ";
    private const int LowestStatus = 100;
    private const int HighestStatus = 599;
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public Recording Recording(ReadOnlyMemory<byte> file)
    {
        try
        {
            var json = new HarJson(JsonSource.Utf8(file.Span));
            Expect(json.Next() ? json.Token : JsonTokenType.None, JsonTokenType.StartObject);
            Recording? recording = null;
            var read = new HashSet<string>(StringComparer.Ordinal);
            while (json.Next() && json.Token == JsonTokenType.PropertyName)
            {
                var field = json.Name;
                json.Next();
                if (field == "log")
                {
                    Once(read, field);
                    recording = Log(ref json);
                }
                else
                {
                    json.SkipChildren();
                }
            }

            Expect(json.Next() ? json.Token : JsonTokenType.None, JsonTokenType.None);
            return recording ?? throw NotAHar();
        }
        catch (JsonException notAHar)
        {
            throw new RecordingNotReadableException(notAHar);
        }
        catch (DecoderFallbackException unreadable)
        {
            throw new RecordingNotReadableException(unreadable);
        }
    }

    private static RecordingNotReadableException NotAHar() => new(new JsonException("not a HAR"));

    private static void Expect(JsonTokenType token, JsonTokenType expected)
    {
        if (token != expected)
        {
            throw NotAHar();
        }
    }

    /// <summary>
    /// The field, the first time the object names it; a second time, <see cref="RecordingFieldRepeatedException"/>.
    /// <paramref name="read"/> keeps only the fields this reader reads, never every key of the object.
    /// </summary>
    private static string Once(HashSet<string> read, string field) =>
        read.Add(field) ? field : throw new RecordingFieldRepeatedException(field);

    /// <summary>As <see cref="Once"/>, for the fields already kept in that map.</summary>
    private static void OnceIn(Dictionary<string, string> kept, string field)
    {
        if (kept.ContainsKey(field[(field.IndexOf('.', StringComparison.Ordinal) + 1)..]))
        {
            throw new RecordingFieldRepeatedException(field);
        }
    }

    /// <summary>The headers of one message, at most <see cref="MostHeaders"/> of them and <see cref="MostValueCharacters"/>
    /// characters, a repeated one collected, never joined until the message is read.</summary>
    private static void Headers(ref HarJson json, MessageFields message)
    {
        if (json.Token != JsonTokenType.StartArray)
        {
            json.SkipChildren();
            return;
        }

        while (json.Next() && json.Token != JsonTokenType.EndArray)
        {
            message.HeaderCount++;
            var header = message.HeaderCount <= MostHeaders ? Pair(ref json) : SkippedPair(ref json);
            var name = PlainText.LowerCaseRoot(PlainText.Strip(header.GetValueOrDefault("name", "")));
            var value = header.GetValueOrDefault("value", "");
            message.HeaderCharacters += name.Length + (long)value.Length;
            if (message.HeaderCharacters > MostValueCharacters)
            {
                throw new RecordingTooLargeException(RecordingBound.ValueCharacters, MostValueCharacters);
            }

            if (name.Length > 0 && !name.StartsWith(':'))
            {
                message.Headers.TryAdd(name, []);
                message.Headers[name].Add(value);
            }
        }
    }

    private static Dictionary<string, string> SkippedPair(ref HarJson json)
    {
        json.SkipChildren();
        return [];
    }

    /// <summary>The text fields of an object, any nested value skipped.</summary>
    private static Dictionary<string, string> Pair(ref HarJson json)
    {
        var pair = new Dictionary<string, string>(StringComparer.Ordinal);
        if (json.Token != JsonTokenType.StartObject)
        {
            json.SkipChildren();
            return pair;
        }

        while (json.Next() && json.Token == JsonTokenType.PropertyName)
        {
            var field = json.Name;
            json.Next();
            if (json.Token == JsonTokenType.String && field is "name" or "value")
            {
                OnceIn(pair, "header." + field);
                pair[field] = json.Text();
            }
            else
            {
                json.SkipChildren();
            }
        }

        return pair;
    }

    private static JavaUri? Url(string text)
    {
        var url = JavaUri.Parse(text);
        return url is { Scheme: { } scheme, Host: not null } && PlainText.LowerCaseRoot(scheme) is "http" or "https" ? url : null;
    }

    /// <summary>Java's <c>Integer.parseInt(text.strip())</c>, 0 where it throws.</summary>
    private static int Status(string text)
    {
        var digits = PlainText.Strip(text);
        var negative = digits.StartsWith('-');
        var unsigned = negative || digits.StartsWith('+') ? digits[1..] : digits;
        if (unsigned.Length == 0 || !unsigned.All(char.IsDigit))
        {
            return 0;
        }

        var value = 0L;
        foreach (var digit in unsigned)
        {
            value = (value * 10) + CharUnicodeInfo.GetDecimalDigitValue(digit);
            if (value > int.MaxValue + 1L)
            {
                return 0;
            }
        }

        return negative ? (int)-value : value > int.MaxValue ? 0 : (int)value;
    }

    private Recording Log(ref HarJson json)
    {
        Expect(json.Token, JsonTokenType.StartObject);
        Recording? recording = null;
        var read = new HashSet<string>(StringComparer.Ordinal);
        while (json.Next() && json.Token == JsonTokenType.PropertyName)
        {
            var name = json.Name;
            json.Next();
            if (name == "entries")
            {
                Once(read, name);
                recording = Entries(ref json);
            }
            else
            {
                json.SkipChildren();
            }
        }

        return recording ?? throw NotAHar();
    }

    private Recording Entries(ref HarJson json)
    {
        Expect(json.Token, JsonTokenType.StartArray);
        var calls = new List<RecordedCall>();
        var entries = 0;
        while (json.Next() && json.Token != JsonTokenType.EndArray)
        {
            entries++;
            if (entries > entryLimit)
            {
                throw new RecordingTooLargeException(RecordingBound.Entries, entryLimit);
            }

            var call = Entry(ref json).Call();
            if (call is not null)
            {
                calls.Add(call);
            }
        }

        return new Recording([.. calls], new IgnoredEntries(entries - calls.Count));
    }

    /// <summary>The fields of one entry an exchange needs, every other value skipped.</summary>
    private EntryFields Entry(ref HarJson json)
    {
        var entry = new EntryFields();
        if (json.Token != JsonTokenType.StartObject)
        {
            json.SkipChildren();
            return entry;
        }

        var read = new HashSet<string>(StringComparer.Ordinal);
        while (json.Next() && json.Token == JsonTokenType.PropertyName)
        {
            var field = json.Name;
            json.Next();
            switch (field)
            {
                case "request":
                    Message(ref json, entry.Request, ["method", "url"], "postData", Once(read, field));
                    break;
                case "response":
                    Message(ref json, entry.Response, ["status"], "content", Once(read, field));
                    break;
                default:
                    json.SkipChildren();
                    break;
            }
        }

        return entry;
    }

    /// <summary>Reads a request or a response: its scalar fields, its headers and its body.</summary>
    private void Message(ref HarJson json, MessageFields message, string[] scalars, string bodyField, string side)
    {
        if (json.Token != JsonTokenType.StartObject)
        {
            json.SkipChildren();
            return;
        }

        var read = new HashSet<string>(StringComparer.Ordinal);
        while (json.Next() && json.Token == JsonTokenType.PropertyName)
        {
            var field = json.Name;
            json.Next();
            if (scalars.Contains(field) && json.IsScalar)
            {
                Once(read, side + "." + field);
                message.Scalars[field] = json.ValueAsString("");
            }
            else if (field == "headers")
            {
                Once(read, side + "." + field);
                Headers(ref json, message);
            }
            else if (field == bodyField)
            {
                Once(read, side + "." + field);
                Body(ref json, message);
            }
            else
            {
                json.SkipChildren();
            }
        }
    }

    private void Body(ref HarJson json, MessageFields message)
    {
        var content = new Dictionary<string, string>(StringComparer.Ordinal);
        if (json.Token != JsonTokenType.StartObject)
        {
            json.SkipChildren();
            return;
        }

        while (json.Next() && json.Token == JsonTokenType.PropertyName)
        {
            var name = json.Name;
            json.Next();
            if (json.Token == JsonTokenType.String && name is "text" or "encoding")
            {
                OnceIn(content, "body." + name);
                content[name] = json.Text();
            }
            else
            {
                json.SkipChildren();
            }
        }

        message.Body = Body(content);
    }

    private MessageBody? Body(Dictionary<string, string> content)
    {
        var text = content.GetValueOrDefault("text", "");
        var encoded = PlainText.EqualsIgnoringCase(Base64, content.GetValueOrDefault("encoding", ""));
        var body = encoded ? Decoded(text) : text;
        return body is { Length: > 0 } && body.Length <= bodyLimit ? new MessageBody(body) : null;
    }

    /// <summary>
    /// The text a base64 body holds when it is UTF-8; none when its decoded length would pass the bound, checked before it
    /// is decoded.
    /// </summary>
    private string? Decoded(string encoded)
    {
        if (encoded.Length / 4L * 3L > bodyLimit * 4L)
        {
            return null;
        }

        try
        {
            return StrictUtf8.GetString(MimeBase64.Decode(encoded));
        }
        catch (FormatException)
        {
            return null;
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>What one side of an entry gave: its scalar fields, headers and body.</summary>
    private sealed class MessageFields
    {
        public Dictionary<string, string> Scalars { get; } = new(StringComparer.Ordinal);

        public SortedDictionary<string, List<string>> Headers { get; } = new(StringComparer.Ordinal);

        public MessageBody? Body { get; set; }

        public int HeaderCount { get; set; }

        public long HeaderCharacters { get; set; }

        /// <summary>Its headers, the values of a repeated one joined by <c>", "</c>.</summary>
        public Headers JoinedHeaders() =>
            new(Headers.Select(header => KeyValuePair.Create(header.Key, string.Join(Joined, header.Value))));
    }

    /// <summary>What one entry gave, a call when it is one.</summary>
    private sealed class EntryFields
    {
        public MessageFields Request { get; } = new();

        public MessageFields Response { get; } = new();

        public RecordedCall? Call()
        {
            var method = PlainText.Strip(Request.Scalars.GetValueOrDefault("method", ""));
            var status = Status(Response.Scalars.GetValueOrDefault("status", ""));
            var url = Url(Request.Scalars.GetValueOrDefault("url", ""));
            if (method.Length == 0 || status < LowestStatus || status > HighestStatus || url is null)
            {
                return null;
            }

            var path = url.RawPath is { Length: > 0 } raw ? raw : "/";
            var exchange = new Exchange(
                new ExchangeRequest(
                    new RequestLine(new HttpMethod(PlainText.UpperCaseRoot(method)), new RequestTarget(path, url.RawQuery)),
                    new HttpMessage(Request.JoinedHeaders(), Request.Body)),
                new ExchangeResponse(new StatusCode(status), new HttpMessage(Response.JoinedHeaders(), Response.Body)));
            return new RecordedCall(new HostName(url.Host!), exchange);
        }
    }
}
