using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Cli;

/// <summary>
/// What became of a call of <c>foundry call</c> (FR-503): the one model its two forms are written from, the line of
/// <see cref="AnswerLine"/> and the document of <c>--json</c>, so that they never tell two things. The document is the
/// published schema <c>schemas/call-answer.v1.json</c>: every key at each call, null when it has nothing to say, and none
/// removed nor renamed without another <see cref="SchemaVersion"/>. The answer of the API is there as it is, its status
/// first.
/// </summary>
internal sealed record CallReport(string Outcome, string Api, string Operation)
{
    /// <summary>The outcome of an answer the contract does not declare.</summary>
    public const string UndeclaredResponse = "undeclared-response";

    /// <summary>The outcome of a call that was not sent.</summary>
    public const string UsageError = "usage-error";

    /// <summary>The outcome of a call the mock, the recette, or the Foundry instance, did not answer.</summary>
    public const string Unavailable = "unavailable";

    /// <summary>The target of a call whose <c>--target</c> names none.</summary>
    public const string NoTarget = "none";

    [JsonPropertyOrder(-1)]
    public int SchemaVersion { get; } = 1;

    public string Target { get; init; } = CallTargetOption.Mock;

    public int? Status { get; init; }

    public CallErrorViewModel? Error { get; init; }

    public CallRefusalReport? Refusal { get; init; }

    public string? MediaType { get; init; }

    /// <summary>The body as JSON; none when it is empty, is not JSON or is nested too deep.</summary>
    public JsonElement? Body { get; init; }

    /// <summary>The body as text when it is not JSON, is nested too deep, or holds half a surrogate pair, which no text is; none otherwise.</summary>
    public string? Text { get; init; }

    /// <summary>The reason of the notice that the media type is withheld, which the line does not show.</summary>
    public const string MediaTypeWithheld = "Recette" + nameof(CallNotice.MediaTypeWithheld);

    /// <summary>What is told beside the answer of a recette (FR-502); none otherwise.</summary>
    public IReadOnlyList<CallNoticeReport>? Notices { get; init; }

    /// <summary>The report of an answer.</summary>
    public static CallReport Of(CallOperationQuery call, CalledOperationViewModel called)
    {
        var body = Json(called.Answer.Body);
        return new CallReport(NameOf(called.Outcome), call.Api.Value, call.Operation.Text)
        {
            Status = called.Answer.Status,
            Error = called.Error,
            MediaType = called.Answer.MediaType,
            Body = body,
            Text = body is null && called.Answer.Body.Length > 0 ? called.Answer.Body : null,
        };
    }

    /// <summary>The report without anything the answer brought, but its status and what is told beside it.</summary>
    public CallReport WithoutAnswer() => this with { Error = null, MediaType = string.Empty, Body = null, Text = null };

    /// <summary>The document, on one line of ASCII: what is outside it is written by its code, so no terminal acts on it.</summary>
    public string Document() => JsonSerializer.Serialize(this, CallReportJson.Default.CallReport) + "\n";

    /// <summary>One level under the depth <see cref="CallReportJson"/> writes, as the document holds the body: a deeper body is a text.</summary>
    private const int DeepestBody = 63;

    private static string NameOf(CallOutcome outcome) => outcome switch
    {
        CallOutcome.Success => "success",
        CallOutcome.DeclaredError => "declared-error",
        _ => UndeclaredResponse,
    };

    private static JsonElement? Json(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = DeepestBody });
            // Written once: a document that holds half a surrogate pair is read, but cannot be written.
            return JsonSerializer.SerializeToElement(document.RootElement, CallReportJson.Default.JsonElement);
        }
        catch (Exception unread) when (unread is JsonException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }
}

/// <summary>Why a call has no answer: the code of the reason, the same in every language, and its message in the person's.</summary>
internal sealed record CallRefusalReport(string Reason, string Message);

/// <summary>What is told beside an answer: the code of the reason, the same in every language, and its message in the person's.</summary>
internal sealed record CallNoticeReport(string Reason, string Message);

/// <summary>The JSON of the report, generated at build time (Native AOT, no reflection): camel-case names, null written.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(CallReport))]
[JsonSerializable(typeof(JsonElement))]
internal sealed partial class CallReportJson : JsonSerializerContext;
