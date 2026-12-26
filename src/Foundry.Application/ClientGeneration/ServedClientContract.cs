using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The contract to generate from: the name and version of the API, its text, whose only server is the mock of the API when a
/// catalogue serves it, and its operations, those without <c>operationId</c> included (EP-004-S04).
/// </summary>
public sealed record ServedClientContract(ApiIdentity Api, string Content, ClientOperations Operations)
{
    /// <summary>The address the code calls by itself, for a contract the person holds; none when it gives none that can be called.</summary>
    public ApiAddress? Address { get; init; }
}
