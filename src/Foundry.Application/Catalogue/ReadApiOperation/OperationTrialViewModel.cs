using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The trial of an operation on the mock of its API (FR-104, FR-105, EP-001-S08): its one target, the address of the mock
/// of the API, and the examples that pre-fill it, each with its request, whose values the person may change (P1.5).
/// </summary>
public sealed record OperationTrialViewModel(string Target, IReadOnlyList<TryableExampleViewModel> Examples)
{
    /// <summary>The trial on the mock at <paramref name="target"/>, pre-filled by these examples, each with its request among those kept.</summary>
    public static OperationTrialViewModel Of(MockAddress target, IReadOnlyList<DeliveredApiExample> tryable, IReadOnlyList<ImportedExampleRequest> requests) =>
        new(target.Value, [.. tryable.Select(example => TryableExampleViewModel.Of(example, requests.First(request => request.ExampleOf() == example.Example)))]);
}

/// <summary>An example that pre-fills the trial: its name, whether it is nominal or an error, the status of its response when known, and its request.</summary>
public sealed record TryableExampleViewModel(string Example, string Kind, string? Status, ExampleRequestViewModel Request)
{
    /// <summary>This reviewed example and its request, as the trial shows them.</summary>
    public static TryableExampleViewModel Of(DeliveredApiExample example, ImportedExampleRequest request)
    {
        var shown = OperationExampleViewModel.Of(example);
        return new(shown.Example, shown.Kind, shown.Status, new ExampleRequestViewModel(request.Method, request.Path, request.Query, request.Headers, request.Body));
    }
}

/// <summary>The request of an example as the trial sends it: its verb, its path, its query string, its headers and its body as text.</summary>
public sealed record ExampleRequestViewModel(string Method, string Path, string Query, IReadOnlyDictionary<string, string> Headers, string Body);
