using System.Text;
using System.Text.Json;
using Foundry.Api.Security;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace Foundry.Api.Shared;

/// <summary>
/// How long what the HTTP API receives may be: each text of an address, of a header, of a JSON body or of a form <see cref="LongestText"/> characters, unless
/// the route reads a longer one (<see cref="LongText"/>); each list and each object <see cref="MostItems"/> items. Past it, the call is refused before its route runs,
/// with the name of the field and its limit, never with its value. A route that reads a file of its own format holds it to its own size.
/// </summary>
internal sealed class ReceivedSizes(IReadOnlyList<LongText> longer)
{
    private const int LongestText = 2_000;
    public const int LongestName = 200;
    private const int MostItems = 1_000;

    private static readonly string[] Headers = [CallerTeamSpace.Header, HeaderNames.IfMatch];

    /// <summary>Once the caller is known, before anything reads what they sent. The body is read for the routes that read JSON, and for them alone.</summary>
    public static async Task HoldAsync(HttpContext context, RequestDelegate next)
    {
        if (context.GetEndpoint() is { } route && context.Request.Path.StartsWithSegments("/api"))
        {
            var sizes = Of(context);
            sizes.HoldAddress(context.Request);
            if (route.Metadata.GetMetadata<IAcceptsMetadata>() is not null && context.Request.HasJsonContentType())
            {
                await sizes.HoldJsonAsync(context.Request);
            }
        }

        await next(context);
    }

    public static ReceivedSizes Of(HttpContext context) => new(context.GetEndpoint()!.Metadata.GetOrderedMetadata<LongText>());

    /// <summary>The fields of a form, and the names of its files.</summary>
    public void Hold(IFormCollection form)
    {
        foreach (var (name, values) in form)
        {
            HoldName("form", name);
            HoldAll(name, values);
        }

        foreach (var file in form.Files)
        {
            HoldName("form", file.Name);
            HoldText(file.Name, file.FileName);
        }
    }

    private void HoldAddress(HttpRequest request)
    {
        foreach (var (name, value) in request.RouteValues)
        {
            HoldText(name, value as string);
        }

        foreach (var (name, values) in request.Query)
        {
            HoldName("query", name);
            HoldAll(name, values);
        }

        foreach (var name in Headers)
        {
            HoldAll(name, request.Headers[name]);
        }
    }

    private void HoldAll(string name, StringValues values)
    {
        HoldItems(name, values.Count);
        foreach (var value in values)
        {
            HoldText(name, value);
        }
    }

    /// <summary>JSON travels in UTF-8 (RFC 8259): written in other characters, it is another type of content. The body stays readable for the route.</summary>
    private async Task HoldJsonAsync(HttpRequest request)
    {
        var type = MediaTypeHeaderValue.Parse(request.ContentType);
        if (type.Charset.HasValue && !HeaderUtilities.RemoveQuotes(type.Charset).Equals("utf-8", StringComparison.OrdinalIgnoreCase))
        {
            throw MultipartUpload.OtherContent();
        }

        request.ContentType = type.MediaType.Value;
        var body = new MemoryStream();
        await request.Body.CopyToAsync(body, request.HttpContext.RequestAborted);
        new ReceivedJson(this).Hold(body.GetBuffer().AsSpan(0, (int)body.Length));
        body.Position = 0;
        request.Body = body;
    }

    private void HoldText(string field, string? text) => HoldText(text, MostOf(field), () => field);

    public int MostOf(string field) => longer.FirstOrDefault(one => one.Field.Equals(field, StringComparison.OrdinalIgnoreCase))?.Most ?? LongestText;

    /// <summary>The place is asked for only to refuse: to write it for each value would cost more than to read them all.</summary>
    public static void HoldText(string? text, int most, Func<string> place)
    {
        if (CharactersOf(text) > most)
        {
            throw new ReceivedTooLongException(ReceivedTooLongException.Text, place(), most);
        }
    }

    /// <summary>A name the caller gives to a field: named by what holds it, since it is itself what is too long.</summary>
    private static void HoldName(string holder, string name) => HoldText(name, LongestName, () => holder);

    private static void HoldItems(string field, int items) => HoldItems(items, () => field);

    public static void HoldItems(int items, Func<string> place)
    {
        if (items > MostItems)
        {
            throw new ReceivedTooLongException(ReceivedTooLongException.List, place(), MostItems);
        }
    }

    /// <summary>The characters a person counts, as the contract does: one for an emoji, which .NET holds in two.</summary>
    private static int CharactersOf(string? text) => (text ?? string.Empty).EnumerateRunes().Count();
}

/// <summary>A JSON body, read once before its route to measure its texts, its lists and its objects.</summary>
internal sealed class ReceivedJson(ReceivedSizes sizes)
{
    private const string Whole = "body";

    /// <summary>The way from the whole body to the value read: a field, or an item of a list.</summary>
    private readonly List<(string? Field, int Item)> way = [];

    /// <summary>JSON that does not read is left to the route, which says where it stops.</summary>
    public void Hold(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json.StartsWith(Encoding.UTF8.Preamble) ? json[Encoding.UTF8.Preamble.Length..] : json);
        try
        {
            if (reader.Read())
            {
                HoldValue(ref reader);
            }
        }
        catch (JsonException)
        {
        }
    }

    private void HoldValue(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                ReceivedSizes.HoldText(TextAt(ref reader), sizes.MostOf(Top), Place);
                break;
            case JsonTokenType.StartArray:
                for (var item = 0; reader.Read() && reader.TokenType != JsonTokenType.EndArray; item++)
                {
                    ReceivedSizes.HoldItems(item + 1, Place);
                    HoldWithin(ref reader, (null, item));
                }

                break;
            case JsonTokenType.StartObject:
                for (var field = 1; reader.Read() && reader.TokenType != JsonTokenType.EndObject; field++)
                {
                    ReceivedSizes.HoldItems(field, Place);
                    var name = TextAt(ref reader);
                    ReceivedSizes.HoldText(name, ReceivedSizes.LongestName, Place);
                    reader.Read();
                    HoldWithin(ref reader, (name, 0));
                }

                break;
        }
    }

    private void HoldWithin(ref Utf8JsonReader reader, (string? Field, int Item) step)
    {
        way.Add(step);
        HoldValue(ref reader);
        way.RemoveAt(way.Count - 1);
    }

    /// <summary>The text here; malformed when it is none, such as half of an emoji.</summary>
    private string TextAt(ref Utf8JsonReader reader)
    {
        try
        {
            return reader.GetString()!;
        }
        catch (InvalidOperationException)
        {
            throw new MalformedRequestException(Place());
        }
    }

    /// <summary>The field of the body the value is in.</summary>
    private string Top => way is [{ Field.Length: > 0 } first, ..] ? first.Field : Whole;

    /// <summary>Where the value is; only its field when the names on the way, which the caller chose, are too long to repeat.</summary>
    private string Place()
    {
        var place = string.Concat(way.Select(step => step.Field is null ? $"[{step.Item}]" : $".{step.Field}")).TrimStart('.');
        return place.Length is 0 or > ReceivedSizes.LongestName ? Top : place;
    }
}

/// <summary>A field of this route longer than the others: a whole file, a text a person writes.</summary>
internal sealed record LongText(string Field, int Most);

/// <summary>A text or a list longer than the API reads: refused (400) with the field and its limit.</summary>
internal sealed class ReceivedTooLongException(string reason, string place, int most) : Exception(reason)
{
    public const string Text = "TextTooLong";
    public const string List = "ListTooLong";

    public string Place { get; } = place;

    public int Most { get; } = most;
}
