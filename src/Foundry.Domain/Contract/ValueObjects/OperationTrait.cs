namespace Foundry.Domain.Contract;

/// <summary>What the security rules (E1.18) and the expected errors (E1.9) read of an operation.</summary>
public enum OperationTrait
{
    Unsecured,
    Public,
    NumericIdentifier,
    ChangesState,

    /// <summary>Its path names the resource it reaches (<c>/customers/by-siren/{siren}</c>): a 404 is expected.</summary>
    IdentifiedResource,

    /// <summary>Its request body has a schema with constraints (required fields, a format, a pattern, an enum, a bound): a 400 is expected.</summary>
    ConstrainedBody,

    /// <summary>A security requirement applies to it, its own or the document's: a 401 is expected.</summary>
    Authenticated,

    /// <summary>The security requirement that applies to it names scopes: a 403 is expected.</summary>
    ScopedAuthorization,
}
