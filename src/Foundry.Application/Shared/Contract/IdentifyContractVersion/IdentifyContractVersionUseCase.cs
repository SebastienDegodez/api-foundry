using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Published query of Contract governance (FR-301): what a contract text is, read by <see cref="IContractShapes"/>: the
/// name of its API (<c>info.title</c>), its version, the print of its shape and version (<see cref="ShapePrint"/>,
/// unchanged by a description, an example or a comment), and each operation, by its verb and path and its
/// <c>operationId</c>. None when the text is not an OpenAPI 3.x document or is beyond the bounds of the shape.
/// </summary>
public sealed class IdentifyContractVersionUseCase(IContractShapes shapes)
{
    public IdentifiedContract? Identify(string content)
    {
        try
        {
            var shape = shapes.Shape(content);
            var names = shapes.Names(content);
            return new IdentifiedContract(names.Title, shape.Version.Text, ShapePrint.Of(shape).Digest, names.Operations);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
