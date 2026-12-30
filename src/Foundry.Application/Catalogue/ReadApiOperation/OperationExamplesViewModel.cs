using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples of an operation (FR-104): those a person reviewed and a merged pull request delivered, then, apart, those the
/// team's rule accepted, never reviewed; never one whose pull request did not merge.
/// </summary>
public sealed record OperationExamplesViewModel(IReadOnlyList<OperationExampleViewModel> Reviewed, IReadOnlyList<OperationExampleViewModel> Automatic)
{
    /// <summary>Whether every reviewed example of the operation is verified, as the domain decides it (EP-001-S13).</summary>
    public bool AllVerified { get; init; }

    /// <summary>These examples, each reviewed one Microcks holds with its address on this page of its console.</summary>
    public OperationExamplesViewModel In(MicrocksPage console) => this with
    {
        Reviewed = [.. Reviewed.Select(example => example.Exchange is null ? example : example with { MicrocksUrl = console.Showing(example.Example).Value })],
    };

    /// <summary>No example delivered for the operation.</summary>
    public static OperationExamplesViewModel None { get; } = new([], []);

    /// <summary>The examples of this operation among those of its API.</summary>
    public static OperationExamplesViewModel Of(ApiExamples examples, OperationKey operation) => new(
        [.. examples.ReviewedOf(operation).Select(OperationExampleViewModel.Of)],
        [.. examples.AutomaticOf(operation).Select(OperationExampleViewModel.Of)])
    {
        AllVerified = examples.AllVerifiedOf(operation),
    };

    /// <summary>
    /// The examples of this operation among those of its API, each reviewed one with its request and its response among
    /// those the last pass kept (EP-001-S22).
    /// </summary>
    public static OperationExamplesViewModel Of(ApiExamples examples, OperationKey operation, IReadOnlyList<ImportedExampleRequest> requests) => new(
        [.. examples.ReviewedOf(operation).Select(example => OperationExampleViewModel.Of(example) with
        {
            Exchange = ExampleExchangeViewModel.Of(example, requests),
            ReadableByAgents = examples.AreReadableByAgents(example.Example, otherwise: false),
        })],
        [.. examples.AutomaticOf(operation).Select(OperationExampleViewModel.Of)])
    {
        AllVerified = examples.AllVerifiedOf(operation),
    };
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
    /// <summary>Whether it is verified: reviewed by a person and its last test in Microcks passed, as the domain decides it (EP-001-S13).</summary>
    public bool Verified { get; init; }

    /// <summary>Its last test in Microcks, passed or failed, and when it was launched; none when no test replayed it.</summary>
    public ExampleLastTestViewModel? LastTest { get; init; }

    /// <summary>
    /// Its request and its response as Microcks imported them from the example delivered (EP-001-S22, FR-104); none for an
    /// example the team's rule accepted, or whose request the last pass did not keep.
    /// </summary>
    public ExampleExchangeViewModel? Exchange { get; init; }

    /// <summary>Its address in the console of Microcks (P1.4); none when Foundry knows no Microcks, or when the last pass read nothing of it there.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MicrocksUrl { get; init; }

    /// <summary>
    /// Whether an agent may read its request and its response, as the domain decides it (NFR-02): the Markdown follows it; the
    /// page, read by a person, does not carry it.
    /// </summary>
    [JsonIgnore]
    public bool ReadableByAgents { get; init; }

    /// <summary>This example as the page shows it.</summary>
    public static OperationExampleViewModel Of(DeliveredApiExample delivered)
    {
        var (making, endorsement) = (delivered.Trace.Making, delivered.Trace.Endorsement);
        return new(
            delivered.Example.Name, making.Answer.Kind().ToString().ToLowerInvariant(), making.Answer.Status, making.Answer.Technique,
            making.Origins, endorsement.Reviewer?.Name, endorsement.Reviewer?.At, endorsement.DeliveredAt)
        {
            Verified = delivered.Verified(),
            LastTest = delivered.Trace.Replay is { } replay ? new ExampleLastTestViewModel(replay.OutcomeText(), replay.At) : null,
        };
    }
}

/// <summary>The last test of an example in Microcks (EP-001-S13): its outcome (<c>passed</c>, <c>failed</c>) and when it was launched.</summary>
public sealed record ExampleLastTestViewModel(string Outcome, DateTimeOffset At);

/// <summary>The request and the response of an example: the body of its request, the status of its response and its body, as text.</summary>
public sealed record ExampleExchangeViewModel(string Request, string? Status, string? Response)
{
    /// <summary>The request and the response kept of this example; none when the last pass kept no request of it.</summary>
    public static ExampleExchangeViewModel? Of(DeliveredApiExample example, IReadOnlyList<ImportedExampleRequest> requests) =>
        requests.FirstOrDefault(request => request.ExampleOf() == example.Example) is { } kept
            ? new(kept.Body, kept.Response?.Status, kept.Response?.Body)
            : null;
}
