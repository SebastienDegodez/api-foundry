using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The requests of the examples kept beside the operations of an API, as a migration guide may call them (FR-304): the body
/// read as JSON into the values of the call (none when it is empty or no JSON), the query string into its parameters, each
/// value typed by the contract kept beside them.
/// </summary>
internal static class ExampleCalls
{
    private const string OfItems = "[]";

    /// <summary>Each request as a call, in their order; its values untyped when its operation is not described.</summary>
    internal static IEnumerable<ExampleCall> Of(IEnumerable<ImportedExampleRequest> requests, CatalogueOperationDescription? described) =>
        requests.Select(request => new ExampleCall(request.ExampleOf(), Request(request, DescribedRequest.Of(request.Operation, described))));

    private static CallRequest Request(ImportedExampleRequest request, DescribedRequest described) =>
        new(new CallAddress(new CallPath(request.Path, described.PathParameters()), Query(request.Query, described)), Body(request.Body, described));

    private static ValueList<CallMember> Query(string query, DescribedRequest described) =>
        [.. query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .Select(pair => Parameter(Uri.UnescapeDataString(pair[0]), pair.Length > 1 ? Uri.UnescapeDataString(pair[1].Replace('+', ' ')) : string.Empty, described))];

    private static CallMember Parameter(string name, string text, DescribedRequest described) => new(name, described.QueryValue(name, new CallText(text)));

    private static CallValue? Body(string body, DescribedRequest described)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return Value(document.RootElement, string.Empty, described);
        }
        catch (JsonException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    /// <summary>The value at this name of the body, empty for the body itself: a member is named after its object, an item after its list.</summary>
    private static CallValue Value(JsonElement element, string name, DescribedRequest described) => element.ValueKind switch
    {
        JsonValueKind.Object => new CallObject([.. element.EnumerateObject().Select(member => new CallMember(member.Name, Value(member.Value, Under(name, member.Name), described)))]),
        JsonValueKind.Array => new CallList([.. element.EnumerateArray().Select(item => Value(item, name + OfItems, described))]),
        JsonValueKind.String => described.BodyValue(name, new CallText(element.GetString()!)),
        _ => described.BodyValue(name, new CallLiteral(element.GetRawText())),
    };

    private static string Under(string name, string member) => name.Length == 0 ? member : name + "." + member;
}
