using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What an operation takes and gives (P5.3), in the words of its page: the fields of its request, the responses of a success and those of
/// an error, each none when the instance does not know them, which <see cref="Notices"/> then says.
/// </summary>
public sealed record DescribedOperationViewModel(
    ApiVersion Version,
    OperationKey Key,
    IReadOnlyList<DescribedInputViewModel> Inputs,
    IReadOnlyList<OperationAnswerViewModel>? Outputs,
    IReadOnlyList<OperationAnswerViewModel>? Errors)
{
    /// <summary>What the contract says of the operation, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>Whether <c>foundry call</c> takes it: not when it requires what no call sends, as a cookie.</summary>
    public bool Callable { get; init; }

    /// <summary>Whether it writes: it is then called outside the mock only when the person allows it (FR-506).</summary>
    public bool Writes { get; init; }

    /// <summary>The arguments of a call, in the order a person types them.</summary>
    public IReadOnlyList<OperationArgument> Arguments { get; init; } = [];

    /// <summary>Those of <see cref="Arguments"/> a person types once per item.</summary>
    public IReadOnlyList<OperationArgument> Repeated { get; init; } = [];

    /// <summary>What Foundry does not know of the operation, in this order; empty when it knows all the contract says.</summary>
    public IReadOnlyList<DescriptionNotice> Notices { get; init; } = [];

    /// <summary>What the page served says, the same for one operation described alone and for all those of an API.</summary>
    internal static DescribedOperationViewModel Of(ServedDescription served)
    {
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

/// <summary>A field of the request, and whether a call types it itself: a member of the items of an array is given with the whole array.</summary>
public sealed record DescribedInputViewModel(CatalogueField Field, bool Typed);

/// <summary>What Foundry does not know of an operation it describes.</summary>
public enum DescriptionNotice
{
    /// <summary>The last pass of the catalogue kept nothing of what the responses carry: the next one reads them.</summary>
    AnswersUnknown,

    /// <summary>The instance is older than the command line, and serves no response of any API.</summary>
    AnswersNotServed,

    /// <summary>The last pass did not read what the contract says of each field: the next one does.</summary>
    TextsUnknown,
}
