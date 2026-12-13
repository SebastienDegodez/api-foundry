using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples of an operation (FR-104): those a person reviewed and a merged pull request delivered, then, apart, those the
/// team's rule accepted, never reviewed; never one whose pull request did not merge.
/// </summary>
public sealed record OperationExamplesViewModel(IReadOnlyList<OperationExampleViewModel> Reviewed, IReadOnlyList<OperationExampleViewModel> Automatic)
{
    /// <summary>No example delivered for the operation.</summary>
    public static OperationExamplesViewModel None { get; } = new([], []);

    /// <summary>The examples of this operation among those of its API.</summary>
    public static OperationExamplesViewModel Of(ApiExamples examples, OperationKey operation) => new(
        [.. examples.ReviewedOf(operation).Select(OperationExampleViewModel.Of)],
        [.. examples.AutomaticOf(operation).Select(OperationExampleViewModel.Of)]);
}

/// <summary>
/// One example of an operation: its name, whether it is nominal or an error (<c>nominal</c>, <c>error</c>) and the status of
/// its response when known, its technique, the kinds of origin of its values (never a value: NFR-02), who reviewed it and
/// when (none for the team's rule), and when its pull request merged.
/// </summary>
public sealed record OperationExampleViewModel(
    string Example,
    string Kind,
    string? Status,
    string Technique,
    IReadOnlyList<string> Origins,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset DeliveredAt)
{
    /// <summary>This example as the page shows it.</summary>
    public static OperationExampleViewModel Of(DeliveredApiExample delivered)
    {
        var (making, endorsement) = (delivered.Trace.Making, delivered.Trace.Endorsement);
        return new(
            delivered.Example.Name, making.Answer.Kind().ToString().ToLowerInvariant(), making.Answer.Status, making.Answer.Technique,
            making.Origins, endorsement.Reviewer?.Name, endorsement.Reviewer?.At, endorsement.DeliveredAt);
    }
}
