using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// An error response the operation declares and the design gives no example (#626): no request the contract defines tells
/// it apart from the nominal request, so no mock could serve it, and a request invented to reach it would say nothing true
/// about the API. Deduced from the contract, to review.
/// </summary>
public sealed record UnreachableError(OperationKey Operation, UnreachableResponse Response);

/// <summary>The status of an error response no request of the contract reaches, and why (#626).</summary>
public sealed record UnreachableResponse(string Status, UnreachableReason Reason);

/// <summary>Why no request of the contract tells an error response apart from the nominal request (#626).</summary>
public enum UnreachableReason
{
    /// <summary>A 401 or a 403 on an operation whose contract requires no credential in a header.</summary>
    NoCredentialRequired,

    /// <summary>
    /// A 403 next to the 401 of a secured operation: it answers a credential present but not enough, the contract defines no
    /// credential value, and a request without one gets the 401.
    /// </summary>
    CredentialValueUndefined,

    /// <summary>A 404 on an operation whose path names no parameter: no unknown identifier can reach it.</summary>
    NoPathParameter,

    /// <summary>
    /// The validation response when no negative tells it apart: the body has no constraint to violate, and the nominal
    /// request sends no required query parameter nor header to leave out.
    /// </summary>
    NoViolatedConstraint,

    /// <summary>
    /// Any other status (a conflict, a quota, a failure, a rule the contract does not write): the contract ties it to nothing
    /// a request carries.
    /// </summary>
    NotTiedToRequest,
}

/// <summary>The written form of an <see cref="UnreachableReason"/>.</summary>
public static class UnreachableReasonExtensions
{
    /// <summary>The reason as the message files name it.</summary>
    public static string Text(this UnreachableReason reason) => reason.ToString();
}
