namespace Foundry.Domain.Design;

/// <summary>
/// Whether a rule bound the flow of a call to the API measured (E2.4): a bound call that matches none of its operations
/// is an operation its contract does not document; an unbound one, of an imported HAR file, counts only for the operations
/// its path matches. An unmatched flow's calls, and those exported without a service, are never measured.
/// </summary>
public enum CallAttachment
{
    Bound,
    Unbound,
}
