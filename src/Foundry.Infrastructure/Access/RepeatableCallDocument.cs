using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>What is kept of a call asked with an idempotency key, the same in a file and in a row: the print of what it asked, where it stands, its answer.</summary>
internal sealed record RepeatableCallDocument(string Print, CallProgress Progress, string? Answer)
{
    internal static string TextOf(RepeatableCall call) => JsonSerializer.Serialize(
        new RepeatableCallDocument(call.Record.Print.Value, call.Record.Answer.Progress, call.Record.Answer.Text), RepeatableCallJson.Default.RepeatableCallDocument);

    internal static RepeatableCall Read(RepeatableCallId id, string text)
    {
        var document = JsonSerializer.Deserialize(text, RepeatableCallJson.Default.RepeatableCallDocument)!;
        return new(id, new CallRecord(new CallPrint(document.Print), new CallAnswer(document.Progress, document.Answer)));
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(RepeatableCallDocument))]
internal sealed partial class RepeatableCallJson : JsonSerializerContext;
