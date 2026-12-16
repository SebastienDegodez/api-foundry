using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The request of an example Microcks imported (FR-104, EP-001-S08): its operation and its name, the verb, the path resolved
/// with the path parameters of the example, under the address of the mock, the query string (empty when it has none), the
/// body as text (none when it has none) and the headers the example declares.
/// </summary>
public sealed record ImportedExampleRequest(OperationKey Operation, string Example, string Method, string Path, string Query, string? Body)
{
    /// <summary>The headers the example declares, by name; none by default.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
}
