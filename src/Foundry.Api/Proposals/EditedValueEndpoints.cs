using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Api.Proposals;

/// <summary>
/// The example editor of the Review screen asks, at each keystroke, what the schema of the contract says of the value typed
/// (E5.5): <c>POST /api/proposals/{id}/items/validation</c> with the item's <c>operation</c> and <c>itemName</c>, the
/// <c>path</c> of the value and the <c>value</c> typed so far, empty when the person emptied the field. Changes nothing. A
/// body without its item or its path is a bad request (400, no body).
/// </summary>
internal static class EditedValueEndpoints
{
    public static RouteGroupBuilder MapEditedValueValidation(this RouteGroupBuilder api)
    {
        api.MapPost("/proposals/{id}/items/validation", async (string id, EditedValueInput? edited, HttpContext context, CallerTeamSpace caller, ValidateEditedValueUseCase validate,
            CancellationToken cancellation) =>
            edited is { Operation: { } operation, ItemName: { } itemName, Path: { } path } && Given(operation) && Given(itemName) && Given(path)
                ? Results.Ok(ConformanceView.Of(
                    await validate.HandleAsync(new ValidateEditedValueQuery(new ProposalId(id), caller.Of(context),
                        new ReviewItemKey(new OperationKey(operation), new ItemName(itemName)), new ValueEdit(path, edited.Value!)), cancellation),
                    RequestLanguage.Of(context.Request)))
                : Results.BadRequest());
        return api;
    }

    private static bool Given(string text) => !string.IsNullOrWhiteSpace(text);
}

/// <summary>The value a person is typing as JSON (E5.5): the item, by its operation and name, the path of the value and the value typed so far.</summary>
internal sealed record EditedValueInput(string? Operation, string? ItemName, string? Path, string? Value);

/// <summary>
/// What the contract says of an edited value, as JSON (E5.5): whether it conforms and each broken constraint with its reason
/// code, what the schema allows, where under the value (empty at the value itself) and its message in the person's language.
/// </summary>
internal sealed record ConformanceView(bool Conforms, IReadOnlyList<ConformanceView.Finding> Findings)
{
    public static ConformanceView Of(ConformanceFindings findings, Language language)
    {
        var messages = MessageBundle.For(language);
        return new ConformanceView(findings.Conforms(), [.. findings.Stream().Select(finding =>
            new Finding(finding.Reason.Code(), finding.Detail.Allowed.Value, finding.Detail.Location.Value, Message(finding, messages)))]);
    }

    /// <summary>« outside the enum S, M, L », and where under the value when not at the value itself.</summary>
    private static string Message(ConformanceFinding finding, MessageBundle messages)
    {
        var text = messages.Text("conformance." + finding.Reason.Code(), finding.Detail.Allowed.Value).Trim();
        var location = finding.Detail.Location.Value;
        return location.Length == 0 ? text : text + " " + messages.Text("conformance.at", location);
    }

    /// <summary>One broken constraint.</summary>
    internal sealed record Finding(string Reason, string Detail, string Location, string Message);
}
