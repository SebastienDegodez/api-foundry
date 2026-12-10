namespace Foundry.Domain.Contract;

/// <summary>
/// A client error response one trait of an operation makes expected (E1.9): <c>400</c> for a constrained request body,
/// <c>401</c> under a security requirement, <c>403</c> when it names scopes, <c>404</c> for a resource named in the path.
/// </summary>
public sealed record ExpectedError(string Status, OperationTrait Trait)
{
    /// <summary>Every expected error, in status order.</summary>
    public static IReadOnlyList<ExpectedError> All =>
    [
        new("400", OperationTrait.ConstrainedBody),
        new("401", OperationTrait.Authenticated),
        new("403", OperationTrait.ScopedAuthorization),
        new("404", OperationTrait.IdentifiedResource),
    ];
}
