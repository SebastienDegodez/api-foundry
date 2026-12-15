using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the operations of an OpenAPI 3.x contract (FR-103, anti-corruption layer): for each operation of its paths, by its
/// verb and path, its <c>operationId</c> and its first tag, the fields of its request (its parameters, then the properties
/// of its body, nested ones included), their types and the rules the contract gives them (<see cref="DescriptionWalk"/>).
/// The text is read as the shape of a contract is (<see cref="YamlContractShapes"/>): a YAML tree whose local references
/// are followed here, never a file or a URL; a text larger than the bound of its code points, or whose fields would be
/// more than its budget, is refused as too large.
/// </summary>
internal sealed class YamlContractDescriptions : IContractDescriptions
{
    /// <summary>The most fields a description holds whatever the length of its text.</summary>
    private const long FieldLimit = 100_000;

    private const int FieldsPerCharacter = 1;
    private const int FieldAllowance = 10_000;

    public ContractDescription Operations(string content)
    {
        var nodes = new ShapeNodes();
        var root = YamlContractShapes.Bounded(content, nodes);
        return new DescriptionWalk(root, nodes, Math.Min((long)FieldsPerCharacter * content.Length + FieldAllowance, FieldLimit)).Description();
    }
}
