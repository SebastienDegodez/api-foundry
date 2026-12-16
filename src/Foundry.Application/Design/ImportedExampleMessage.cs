using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The request of an example as Microcks imported it (FR-104, FR-105, EP-001-S08): its operation as Microcks names it, its
/// verb and its path template (<c>POST /refunds</c>), the name of the example, the parameters of its request as Microcks
/// lists them (those of its path among those of its query), the headers it declares (several values of one header joined
/// by a comma) and its body as text, empty when none.
/// </summary>
public sealed record ImportedExampleMessage(
    string Operation,
    string Example,
    ExampleRequestParameters Parameters,
    IReadOnlyDictionary<string, string> Headers,
    string Body);
