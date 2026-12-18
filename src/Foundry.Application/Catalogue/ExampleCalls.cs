using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The requests of the examples kept beside the operations of an API, as a migration guide may call them (FR-304): the body
/// read as JSON into the values of the call (none when it is empty or no JSON), the query string into its parameters.
/// </summary>
internal static class ExampleCalls
{
    /// <summary>Each request as a call, in their order.</summary>
    internal static IEnumerable<ExampleCall> Of(IEnumerable<ImportedExampleRequest> requests) =>
        requests.Select(request => new ExampleCall(request.ExampleOf(), new CallRequest(new CallAddress(request.Path, Query(request.Query)), Body(request.Body))));

    private static ValueList<CallMember> Query(string query) =>
        [.. query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Select(pair => new CallMember(Uri.UnescapeDataString(pair[0]), new CallText(pair.Length > 1 ? Uri.UnescapeDataString(pair[1].Replace('+', ' ')) : string.Empty)))];

    private static CallValue? Body(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return Value(document.RootElement);
        }
        catch (JsonException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static CallValue Value(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => new CallObject([.. element.EnumerateObject().Select(member => new CallMember(member.Name, Value(member.Value)))]),
        JsonValueKind.Array => new CallList([.. element.EnumerateArray().Select(Value)]),
        JsonValueKind.String => new CallText(element.GetString()!),
        _ => new CallLiteral(element.GetRawText()),
    };
}
