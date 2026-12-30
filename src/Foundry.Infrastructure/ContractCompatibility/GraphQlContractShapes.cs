using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the shape of a GraphQL schema (anti-corruption layer), as the catalogue reads it (<see cref="GraphQlSchemaDescriptions"/>): the
/// version its heading gives (<see cref="GraphQlHeading"/>) and the facts <c>diff.classifier v1</c> compares (<see cref="GraphQlShapeWalk"/>).
/// A schema whose shape would hold more facts than that of another contract may is refused as too large.
/// </summary>
internal sealed class GraphQlContractShapes(long factLimit) : IContractShapes
{
    private readonly GraphQlSchemaDescriptions descriptions = new();

    public GraphQlContractShapes()
        : this(YamlContractShapes.FactLimit)
    {
    }

    /// <summary>The reader of the host, within the fact limit of the OpenAPI contracts.</summary>
    internal static GraphQlContractShapes From(IConfiguration configuration) =>
        new(FoundrySettings.LargeNumber(configuration, YamlContractShapes.FactLimitSetting, YamlContractShapes.FactLimit));

    public ContractShape Shape(string content) => new(
        new ContractVersion(Names(content).Version),
        new ShapeFacts(new GraphQlShapeWalk(descriptions.Schema(content), new ShapeSheet(ShapeBudget.OfEvents(content, factLimit))).Facts()));

    /// <summary>
    /// The name and the version its heading gives, empty without one, for a text read as a schema then; its operations have no other name
    /// than their own.
    /// </summary>
    public ContractNames Names(string content)
    {
        var heading = GraphQlHeading.Of(content);
        if (heading is null)
        {
            descriptions.Schema(content);
        }

        return new ContractNames(heading?.Name ?? string.Empty, []) { OfGraphQl = true, Version = heading?.Version ?? string.Empty };
    }
}
