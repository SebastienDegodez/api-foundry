using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the version in force of the API holds no operation of that name (FR-103, Q2); the page links to the page of
/// the API, and invents nothing. It names the operations the API holds, so that an agent asks again without another
/// reading (FR-203): only an API the person sees is refused so.
/// </summary>
public sealed class OperationNotFoundException(ApiName api, string operation) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "OperationNotFound";

    public ApiName Api { get; } = api;

    public string Operation { get; } = operation;

    /// <summary>The operations of the version in force, as the page names them; none when the reader does not know them.</summary>
    public IReadOnlyList<string> Known { get; init; } = [];
}
