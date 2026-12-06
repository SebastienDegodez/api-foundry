namespace Foundry.Infrastructure.FoundryInstances;

/// <summary>
/// The Foundry instance refused an exchange: its HTTP status, the reason of the core (<c>ProposalAlreadyApproved</c>,
/// <c>DeliveryBlocked</c>) when it gave one, and its message, already in the person's language.
/// </summary>
public sealed class FoundryRefusedException : Exception
{
    public FoundryRefusedException(int status, string reason, string message)
        : base(message)
    {
        Status = status;
        Reason = reason;
    }

    public FoundryRefusedException()
        : this(0, string.Empty, string.Empty)
    {
    }

    public FoundryRefusedException(string message)
        : this(0, string.Empty, message)
    {
    }

    public FoundryRefusedException(string message, Exception innerException)
        : base(message, innerException)
    {
        Reason = string.Empty;
    }

    /// <summary>The HTTP status of the refusal (400, 401, 403, 404, 409, 422).</summary>
    public int Status { get; }

    /// <summary>The reason of the core, empty when the instance gave none.</summary>
    public string Reason { get; } = string.Empty;
}
