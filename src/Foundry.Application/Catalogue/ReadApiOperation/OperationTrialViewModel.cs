using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The trial of an operation on the mock of its API (FR-104, FR-105, EP-001-S08): its one target, the address of the mock
/// of the API in the Microcks the browser reaches, and the examples that pre-fill it, those a person reviewed whose request
/// the last pass kept. No other target: neither the recette, nor the production, nor an address written by hand.
/// </summary>
public sealed record OperationTrialViewModel(string Target, IReadOnlyList<TryableExampleViewModel> Examples)
{
    /// <summary>The trial on this mock, pre-filled by these examples.</summary>
    public static OperationTrialViewModel Of(MockAddress mock, TryableExamples examples) =>
        new(mock.Value, [.. examples.All.Select(TryableExampleViewModel.Of)]);
}

/// <summary>An example that pre-fills the trial: its name, nominal or error (<c>nominal</c>, <c>error</c>), the status of its response when known, and its request, read only.</summary>
public sealed record TryableExampleViewModel(string Example, string Kind, string? Status, ExampleRequestViewModel Request)
{
    /// <summary>This example as the trial offers it.</summary>
    public static TryableExampleViewModel Of(TryableExample tryable)
    {
        var answer = tryable.Example.Trace.Making.Answer;
        return new(tryable.Example.Example.Name, answer.Kind().ToString().ToLowerInvariant(), answer.Status, ExampleRequestViewModel.Of(tryable.Request));
    }
}

/// <summary>The request of an example as the trial shows it, read only: verb, path under the mock, query string, headers and body as text.</summary>
public sealed record ExampleRequestViewModel(string Method, string Path, string Query, IReadOnlyDictionary<string, string> Headers, string? Body)
{
    /// <summary>This request as the trial shows it.</summary>
    public static ExampleRequestViewModel Of(ExampleRequest request) => new(
        request.Target.Method, request.Target.Address.Path, request.Target.Address.Query,
        request.Message.Headers.DistinctBy(header => header.Name, StringComparer.Ordinal).ToDictionary(header => header.Name, header => header.Value, StringComparer.Ordinal),
        request.Message.Body);
}
