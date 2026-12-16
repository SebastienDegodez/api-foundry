using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the operation of the API has no example of that name to try on its mock (FR-104, FR-105, EP-001-S08): none of
/// that name, one the team's rule accepted, never reviewed, one whose request the last pass did not keep, or one whose
/// request would leave the mock. Foundry sends nothing, and to no other address.
/// </summary>
public sealed class ExampleNotTryableException(ApiName api, string operation, string example) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ExampleNotTryable";

    public ApiName Api { get; } = api;

    public string Operation { get; } = operation;

    public string Example { get; } = example;
}
