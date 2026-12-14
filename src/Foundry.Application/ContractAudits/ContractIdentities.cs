using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractIdentities"/> (FR-301): what a contract text is, read by <see cref="IContractShapes"/>:
/// the name of its API (<c>info.title</c>), its version, the print of its shape and version (<see cref="ShapePrint"/>,
/// unchanged by a description, an example or a comment), and each operation, by its verb and path and its
/// <c>operationId</c>. None when the text is not an OpenAPI 3.x document or is beyond the bounds of the shape. No entry point:
/// the catalogue's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ContractIdentities(IContractShapes shapes) : IContractIdentities
{
    public IdentifiedContract? Identify(string content)
    {
        try
        {
            var shape = shapes.Shape(content);
            var names = shapes.Names(content);
            return new IdentifiedContract(names.Title, shape.Version.Text, ShapePrint.Of(shape).Digest, (IReadOnlyList<IdentifiedOperation>)names.Operations);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
