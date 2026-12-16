using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The trial of an operation on the mock of its API (FR-104, FR-105, EP-001-S08): its one target, the address of the mock
/// of the API the browser reaches, and the examples that may pre-fill it, the reviewed ones whose request the last pass
/// kept, each with that request, read only.
/// </summary>
public sealed record OperationTrialViewModel(string Target, IReadOnlyList<TryableExampleViewModel> Examples)
{
    /// <summary>The trial on the mock at this address, pre-filled by these examples.</summary>
    public static OperationTrialViewModel Of(MockAddress target, TryableExamples examples) =>
        new(target.Value, [.. examples.All.Select(TryableExampleViewModel.Of)]);
}

/// <summary>
/// A reviewed example that pre-fills the trial: its name, whether it is nominal or an error (<c>nominal</c>,
/// <c>error</c>) and the status of its response when known, and its request.
/// </summary>
public sealed record TryableExampleViewModel(string Example, string Kind, string? Status, ExampleRequestViewModel Request)
{
    /// <summary>This example as the trial offers it.</summary>
    public static TryableExampleViewModel Of(TryableExample tryable)
    {
        var shown = OperationExampleViewModel.Of(tryable.Example);
        return new(shown.Example, shown.Kind, shown.Status, ExampleRequestViewModel.Of(tryable.Request));
    }
}

/// <summary>The request of an example, read only: its verb, its path, its query string, the headers it declares and its body as text.</summary>
public sealed record ExampleRequestViewModel(string Method, string Path, string Query, IReadOnlyDictionary<string, string> Headers, string Body)
{
    /// <summary>This request as the trial shows it.</summary>
    public static ExampleRequestViewModel Of(ExampleRequest request)
    {
        var (target, message) = (request.Target, request.Message);
        return new(target.Method, target.Route.Path, target.Route.Query, message.Headers, message.Body);
    }
}
