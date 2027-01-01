using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Api.Proposals;

/// <summary>
/// The example editor of the Review screen asks, at each keystroke, what the schema of the contract says of the value typed
/// (E5.5): <c>POST /api/proposals/{id}/items/validation</c> with the item's <c>operation</c> and <c>itemName</c>, the
/// <c>path</c> of the value and the <c>value</c> typed so far, empty when the person emptied the field. Changes nothing. A
/// body without its item or its path is a <see cref="MalformedRequestException"/> that names them.
/// </summary>
internal static class EditedValueEndpoints
{
    public static RouteGroupBuilder MapEditedValueValidation(this RouteGroupBuilder api)
    {
        api.MapPost("/proposals/{id}/items/validation", async (string id, EditedValueInput? edited, HttpContext context, CallerTeamSpace caller, ValidateEditedValueUseCase validate,
            CancellationToken cancellation) =>
        {
            MalformedRequestException.RequireGiven(("operation", edited?.Operation), ("itemName", edited?.ItemName), ("path", edited?.Path));
            var item = new ReviewItemKey(new OperationKey(edited!.Operation!), new ItemName(edited.ItemName!));
            var query = new ValidateEditedValueQuery(new ProposalId(id), caller.Of(context), item, new ValueEdit(edited.Path!, edited.Value!));
            return ConformanceView.Of(await validate.HandleAsync(query, cancellation), RequestLanguage.Of(context.Request));
        }).WithMetadata(new LongText("value", EditedValueInput.Longest));
        return api;
    }
}

/// <summary>The value a person is typing as JSON (E5.5): the item, by its operation and name, the path of the value and the value typed so far.</summary>
internal sealed record EditedValueInput(string? Operation, string? ItemName, string? Path, string? Value)
{
    /// <summary>The most characters of a value: those of the longest body a person tries (<see cref="Foundry.Domain.Catalogue.TrialChanges"/>).</summary>
    public const int Longest = 256 * 1024;
}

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
            new Finding(finding.Reason.Code(), finding.Detail.Allowed.Value, finding.Detail.Location.Value, Refusals.Conformance(finding, messages)))]);
    }

    /// <summary>One broken constraint.</summary>
    internal sealed record Finding(string Reason, string Detail, string Location, string Message);
}
