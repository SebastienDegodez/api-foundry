using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ICallableOperationsGateway"/> (FR-501, FR-502): asks the Foundry instance, with the person's
/// identity, for the page of the operation (<c>GET /api/portal/apis/{name}/operations/{operation}</c>), and reads the owner of
/// the API, the address of its mock, the fields of the request with their types and rules, and the statuses the
/// contract declares (<see cref="DeclaredResponsesUnknownException"/> when the page says it does not know them,
/// <see cref="DeclaredResponsesNotServedException"/> when it has no such field, as an older instance). An operation the version in
/// force does not name, or names only by its verb and path, as it has no <c>operationId</c>, is
/// <see cref="OperationNotFoundException"/>, as <c>foundry client generate --ops</c> does not take it either; any other
/// refusal passes as it is (<see cref="FoundryRefusedException"/>), in the person's language.
/// </summary>
internal sealed class PortalCallableOperations(FoundryInstance foundry) : ICallableOperationsGateway
{
    private const string Team = "team";

    public async Task<ServedOperation> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            var page = await foundry.ApiOperationAsync(api.Value, operation.Text, cancellationToken);
            var served = page.Path("operation");
            return new ServedOperation(ApiOf(page), NameOf(served, operation) is { } name
                ? new CallableOperation(name, new CallableContract(new CallableFields(served.Path("fields").Elements().SelectMany(Field)), ResponsesOf(served, api)))
                : throw new OperationNotFoundException(api, operation.Text));
        }
        catch (FoundryRefusedException refused) when (refused.Reason == OperationNotFoundException.Reason)
        {
            throw new OperationNotFoundException(api, operation.Text);
        }
    }

    private static CallableApi ApiOf(JsonTree page)
    {
        var owner = page.Path("owner");
        var teams = owner.Path("teams").Elements().Select(team => new TeamSpaceId(team.AsText()));
        return new CallableApi(owner.Path("kind").AsText() == Team ? ApiOwner.Of(teams) : ApiOwner.Unknown(), MockAddress.Served(page.Path("mockUrl").AsText()));
    }

    /// <summary>The name of the operation served, none when it is not the one asked or has no <c>operationId</c>.</summary>
    private static OperationName? NameOf(JsonTree page, OperationId asked)
    {
        var key = page.Path("key").AsText();
        return page.Path("operation").AsText() == asked.Text && asked.Text != key && key.Contains(" /", StringComparison.Ordinal)
            ? new OperationName(new OperationKey(key), asked)
            : null;
    }

    private static DeclaredStatuses ResponsesOf(JsonTree page, ApiName api) => page.Path("responses") switch
    {
        { IsArray: true } responses => new DeclaredStatuses([.. responses.Elements().Select(status => status.AsText())]),
        { IsMissing: true } => throw new DeclaredResponsesNotServedException(api),
        _ => throw new DeclaredResponsesUnknownException(api),
    };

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
