using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the operation offers no example of that name for its trial on the mock (FR-104, FR-105, EP-001-S08): none of
/// that name, one the team's rule accepted, never reviewed, or a reviewed one whose request the last pass did not keep.
/// </summary>
public sealed class ExampleNotTryableException(ApiName api, string operation, string example) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ExampleNotTryable";

    public ApiName Api { get; } = api;

    public string Operation { get; } = operation;

    public string Example { get; } = example;
}
