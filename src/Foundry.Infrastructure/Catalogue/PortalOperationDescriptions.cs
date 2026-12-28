using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IOperationDescriptionsGateway"/> (P5.3): reads the page of the operation, the one <see cref="PortalCallableOperations"/>
/// calls it from and the portal shows, with the person's identity (<c>GET /api/portal/apis/{name}/operations/{operation}</c>). Each
/// field of a request or of a response is taken as the page gives it; what the page does not say stays unsaid.
/// </summary>
internal sealed class PortalOperationDescriptions(FoundryInstance foundry) : IOperationDescriptionsGateway
{
    public async Task<ServedDescription> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken)
    {
        var (page, name) = await PortalPages.OperationPageAsync(foundry, api, operation, cancellationToken);
        var served = page.Path("operation");
        var fields = served.Path("fields");
        var answers = served.Path("answers");
        return new ServedDescription(new ApiVersion(page.Path("version").AsText()), PortalPages.CallableApiOf(page), new OperationSignature(name, PortalPages.FieldsOf(fields)), Fields(fields))
        {
            Description = Text(served.Path("description")),
            Answers = answers.IsArray ? [.. answers.Elements().Select(Answer)] : null,
            ServesAnswers = !answers.IsMissing,
            AwaitsTexts = served.Path("awaitsMeanings").AsBoolean(false),
        };
    }

    private static OperationAnswerViewModel Answer(JsonTree answer) =>
        new(answer.Path("status").AsText(), answer.Path("readable").AsBoolean(false), answer.Path("type") is { IsEmpty: false } type ? Type(type) : null, Fields(answer.Path("fields")))
        {
            Description = Text(answer.Path("description")),
        };

    private static List<CatalogueField> Fields(JsonTree fields) => [.. fields.Elements().Select(Field)];

    private static CatalogueField Field(JsonTree field) =>
        new(field.Path("name").AsText(), field.Path("place").AsText(), Type(field.Path("type")), field.Path("required").AsBoolean(false), Rules(field.Path("rules")))
        {
            Meaning = field.Path("meaning") is { IsEmpty: false } meaning ? Meaning(meaning) : null,
        };

    private static CatalogueFieldType Type(JsonTree type) =>
        new(Text(type.Path("kind")), Text(type.Path("items")), Text(type.Path("format")), Text(type.Path("unit")));

    private static CatalogueFieldRules Rules(JsonTree rules) => new(
        [.. rules.Path("values").Elements().Select(value => value.AsText())],
        Bound(rules.Path("minimum")),
        Bound(rules.Path("maximum")),
        Count(rules.Path("minLength")),
        Count(rules.Path("maxLength")),
        Text(rules.Path("pattern")),
        Count(rules.Path("minItems")),
        Count(rules.Path("maxItems")));

    private static CatalogueFieldMeaning Meaning(JsonTree meaning) => new()
    {
        Description = Text(meaning.Path("description")),
        Default = Text(meaning.Path("default")),
        Example = Text(meaning.Path("example")),
        Deprecated = meaning.Path("deprecated").AsBoolean(false),
    };

    private static CatalogueBound? Bound(JsonTree bound) =>
        Text(bound.Path("value")) is { } value ? new CatalogueBound(value, bound.Path("exclusive").AsBoolean(false)) : null;

    /// <summary>A text the page gives, an empty one included; none for a null or for what the page does not say.</summary>
    private static string? Text(JsonTree text) => text.IsTextual ? text.AsText() : null;

    private static int? Count(JsonTree count) => count.AsText(string.Empty).Length == 0 ? null : count.AsInt(0);
}
