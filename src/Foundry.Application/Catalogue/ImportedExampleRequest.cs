using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The request of an example Microcks imported (EP-001-S08): its operation by its key (<c>POST /refunds</c>), its name, and
/// the request as the example writes it: its verb, its path with the parameters of the example in place, its query string
/// (empty when none), the headers it declares and its body as text (empty when none). The shape is the one stored beside
/// the operations: its property names and their order are the stored JSON, which must not change; the response of the
/// example (EP-001-S22) comes last, and only when kept.
/// </summary>
public sealed record ImportedExampleRequest(
    string Operation,
    string Example,
    string Method,
    string Path,
    string Query,
    IReadOnlyDictionary<string, string> Headers,
    string Body)
{
    /// <summary>The response of the example, kept beside its request (EP-001-S22); none in a document written before responses were kept.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ImportedExampleResponse? Response { get; init; }

    /// <summary>What the trial of the example sends to the mock, beside its address.</summary>
    public MockRequest Sent() => new(Method, Headers, Body);

    /// <summary>Which example of which operation it is the request of.</summary>
    public ExampleOfOperation ExampleOf() => new(new OperationKey(Operation), Example);
}
