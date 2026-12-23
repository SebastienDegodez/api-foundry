using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A mask of an API, for every partner company it is opened to (FR-602): what it hides, and the <c>operationId</c> of the
/// operation when it was masked. The mask follows its operation from one version of the contract to the next by either name:
/// its verb and path, whatever the names of the parameters of the path, or its <c>operationId</c>.
/// </summary>
public sealed partial record PartnerMask(MaskedPart Part, OperationId? Id)
{
    /// <summary>How a person reads the operation: its <c>operationId</c>, else its verb and path.</summary>
    public string OperationName => Id?.Text ?? Part.Operation.Value;

    /// <summary>Whether this mask is about this operation.</summary>
    internal bool Concerns(NamedOperation operation) =>
        Unnamed(Part.Operation) == Unnamed(operation.Key) || (Id is not null && Id == operation.Id);

    /// <summary>The verb and path without the names of the parameters: <c>GET /methods/{}</c>.</summary>
    private static string Unnamed(OperationKey key) => PathParameter().Replace(key.Value, "{}");

    [GeneratedRegex(@"\{[^}]*\}", RegexOptions.CultureInvariant)]
    private static partial Regex PathParameter();
}
