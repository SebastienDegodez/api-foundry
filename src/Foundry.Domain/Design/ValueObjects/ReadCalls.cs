using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>How the calls of an operation read (E2.9, FR-103): the calls each declared body field appears in, and what was not read.</summary>
internal sealed class ReadCalls
{
    private readonly FieldPresences present = new();
    private readonly UnreadCounts unread = new();

    /// <summary>One more call carrying each of these declared body fields.</summary>
    internal void MarkPresent(IEnumerable<BodyFieldPlace> fields) => present.MarkPresent(fields);

    /// <summary>The counts of the declared body fields of that operation.</summary>
    internal ApiTrafficCounts FieldCounts(OperationKey operation) => present.Counts(operation);

    internal UnreadCounts Unread() => unread;
}
