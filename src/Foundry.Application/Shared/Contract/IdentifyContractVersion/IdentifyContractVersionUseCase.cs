using System.Diagnostics.CodeAnalysis;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// Published query of Contract governance (FR-301): what a contract text is, read by <see cref="IContractShapes"/>: the
/// name of its API (<c>info.title</c>), its version, the print of its shape and version (<c>ShapePrint</c>, unchanged by a
/// description, an example or a comment), and each operation, by its verb and path and its <c>operationId</c>. None when
/// the text is not an OpenAPI 3.x document or is beyond the bounds of the shape.
/// </summary>
// Skeleton of EP-003-S02 (DISTILL): DELIVER reads the shape of the text; the suppressions go with it.
#pragma warning disable CS9113
public sealed class IdentifyContractVersionUseCase(IContractShapes shapes)
#pragma warning restore CS9113
{
    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton of EP-003-S02: DELIVER reads the shape")]
    public ContractVersionPrint? Identify(string content) => null;
}
