using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the version in force of the API holds no operation of that name (FR-103, Q2); the page links to the page of
/// the API, and invents nothing.
/// </summary>
public sealed class OperationNotFoundException(ApiName api, string operation) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "OperationNotFound";

    public ApiName Api { get; } = api;

    public string Operation { get; } = operation;
}
