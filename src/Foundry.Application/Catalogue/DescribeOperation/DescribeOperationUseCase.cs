using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DescribeOperationQuery"/> (P5.3): the inputs, the outputs and the errors of an operation, from the page the
/// catalogue serves, never from a second reading of the contract (NFR-P05). Nothing is sent to the mock. Refused as a call of the
/// operation: with <see cref="OperationNotFoundException"/> for one the contract does not name, and with
/// <see cref="ApiWithoutOwnerException"/> for an API no team owns. What the instance does not know is told, never given as empty.
/// </summary>
public sealed class DescribeOperationUseCase(IOperationDescriptionsGateway operations)
{
    public async Task<DescribedOperationViewModel> HandleAsync(DescribeOperationQuery query, CancellationToken cancellationToken)
    {
        var served = await operations.ServedAsync(query.Api, query.Operation, cancellationToken);
        served.Api.RequireOwner(query.Api);
        var arguments = served.Signature.Arguments();
        var declared = new DeclaredStatuses([.. (served.Answers ?? []).Select(answer => answer.Status)]);
        return new DescribedOperationViewModel(
            served.Version,
            served.Signature.Name.Key,
            [.. served.Fields.Select(field => new DescribedInputViewModel(field, arguments.Any(argument => IsOf(argument.Spot, field))))],
            AnswersOf(served, declared.OfSuccess()),
            AnswersOf(served, declared.OfErrors()))
        {
            Description = served.Description,
            Callable = served.Signature.IsCallable(),
            Writes = served.Signature.Name.Writes(),
            Arguments = arguments,
            Repeated = [.. arguments.Where(served.Signature.IsRepeated)],
            Notices = [.. NoticesOf(served)],
        };
    }

    private static List<OperationAnswerViewModel>? AnswersOf(ServedDescription served, IReadOnlyCollection<string> statuses) =>
        served.Answers is { } answers ? [.. answers.Where(answer => statuses.Contains(answer.Status))] : null;

    private static bool IsOf(CallableSpot spot, CatalogueField field) =>
        spot.Name == field.Name && spot.Place.ToString().Equals(field.Place, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<DescriptionNotice> NoticesOf(ServedDescription served)
    {
        if (served.Answers is null)
        {
            yield return served.ServesAnswers ? DescriptionNotice.AnswersUnknown : DescriptionNotice.AnswersNotServed;
        }
        if (served.AwaitsTexts)
        {
            yield return DescriptionNotice.TextsUnknown;
        }
    }
}
