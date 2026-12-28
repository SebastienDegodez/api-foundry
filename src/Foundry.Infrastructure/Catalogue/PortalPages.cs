using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// What the pages of the portal say of an API and of its operations (FR-501), read once for each command that asks for them:
/// the owner of the API, the name of an operation, the fields of its request.
/// </summary>
internal static class PortalPages
{
    private const string Team = "team";
    private const string Common = "common";

    /// <summary>The page of an API, which always names its owner; <see cref="CatalogueAnswerUnreadableException"/> for any other answer.</summary>
    public static JsonTree ApiPage(JsonTree answer) => answer.Path("owner").IsMissing ? throw new CatalogueAnswerUnreadableException() : answer;

    /// <summary>
    /// The page of an operation asked by its <c>operationId</c>, with the person's identity, and its name. An operation the version in
    /// force does not name, or names only by its verb and path, is <see cref="OperationNotFoundException"/>, as <c>foundry client
    /// generate --ops</c> does not take it either; any other refusal of the instance passes as it is, in the person's language.
    /// </summary>
    public static async Task<(JsonTree Page, OperationName Name)> OperationPageAsync(FoundryInstance foundry, ApiName api, OperationId operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            var page = ApiPage(await foundry.ApiOperationAsync(api.Value, operation.Text, cancellationToken));
            return NameOf(page.Path("operation")) is { Identifier: { } named } name && named == operation
                ? (page, name)
                : throw new OperationNotFoundException(api, operation.Text);
        }
        catch (FoundryRefusedException refused) when (refused.Reason == OperationNotFoundException.Reason)
        {
            throw new OperationNotFoundException(api, operation.Text);
        }
    }

    /// <summary>The API of the page: its owner, and the address of its mock.</summary>
    public static CallableApi CallableApiOf(JsonTree page) => new(OwnerOf(page), MockAddress.Served(page.Path("mockUrl").AsText()));

    /// <summary>The owner a page names: its teams, no team, or one Foundry cannot tell, which an owner of any other kind is.</summary>
    public static ApiOwner OwnerOf(JsonTree page)
    {
        var owner = page.Path("owner");
        return owner.Path("kind").AsText() switch
        {
            Team => ApiOwner.Of(owner.Path("teams").Elements().Select(team => new TeamSpaceId(team.AsText()))),
            Common => ApiOwner.Common(),
            _ => ApiOwner.Unknown(),
        };
    }

    /// <summary>
    /// The name of an operation: its verb and path, and its <c>operationId</c>, none when the portal names the operation by its
    /// verb and path, or serves one no request reaches.
    /// </summary>
    public static OperationName NameOf(JsonTree operation)
    {
        var (key, name) = (operation.Path("key").AsText(), operation.Path("operation").AsText());
        return new OperationName(new OperationKey(key), name != key && key.Contains(" /", StringComparison.Ordinal) ? new OperationId(name) : null);
    }

    /// <summary>The fields whose place is one a request has.</summary>
    public static CallableFields FieldsOf(JsonTree fields) => new(fields.Elements().SelectMany(Field));

    /// <summary>The field, when its place is one a request has.</summary>
    private static CallableField[] Field(JsonTree field)
    {
        var (type, rules) = (field.Path("type"), field.Path("rules"));
        return Enum.TryParse<CallPlace>(field.Path("place").AsText(), ignoreCase: true, out var place)
            ? [new CallableField(
                new CallableSpot(place, field.Path("name").AsText()),
                new CallableRule(field.Path("required").AsBoolean(false), new CallableType(
                    new CallableKind(Text(type.Path("kind")), Text(type.Path("items"))),
                    new CallableValues([.. rules.Path("values").Elements().Select(value => value.AsText())], new CallableRange(Bound(rules.Path("minimum")), Bound(rules.Path("maximum")))))))]
            : [];
    }

    private static CallableBound? Bound(JsonTree bound) =>
        Text(bound.Path("value")) is { } value ? new CallableBound(value, bound.Path("exclusive").AsBoolean(false)) : null;

    private static string? Text(JsonTree text) => text.AsText(string.Empty) is { Length: > 0 } written ? written : null;
}
