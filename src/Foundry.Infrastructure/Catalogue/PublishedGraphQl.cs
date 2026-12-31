using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>The GraphQL schema Contract governance publishes, translated field by field into the catalogue's own records.</summary>
internal static class PublishedGraphQl
{
    internal static CatalogueGraphQl Of(ContractGraphQl described) =>
        new(true, [.. described.Roots.Select(root => new CatalogueGraphQlRoot(root.Verb.ToString().ToUpperInvariant(), root.Type))], [.. described.Types.Select(Type)]);

    private static CatalogueGraphQlType Type(DescribedGraphQlType type) => new(type.Name, Kind(type.Kind))
    {
        Description = type.Description,
        Fields = Fields(type.Fields),
        Names = type.Names.Count == 0 ? null : [.. type.Names.Select(name => new CatalogueGraphQlName(name.Name) { Deprecation = name.Deprecation, Description = name.Description })],
    };

    private static List<CatalogueGraphQlField>? Fields(IReadOnlyList<DescribedGraphQlField> fields) => fields.Count == 0 ? null : [.. fields.Select(Field)];

    private static CatalogueGraphQlField Field(DescribedGraphQlField field) => new(field.Name, field.Type)
    {
        Description = field.Description,
        Deprecation = field.Deprecation,
        Default = field.ShownDefault,
        Arguments = Fields(field.Arguments),
    };

    private static string Kind(DescribedGraphQlKind kind) => kind switch
    {
        DescribedGraphQlKind.Scalar => "scalar",
        DescribedGraphQlKind.Enumeration => "enum",
        DescribedGraphQlKind.Output => "object",
        DescribedGraphQlKind.Interface => "interface",
        DescribedGraphQlKind.Union => "union",
        DescribedGraphQlKind.Input => "input",
        DescribedGraphQlKind.OneOfInput => "oneOfInput",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
