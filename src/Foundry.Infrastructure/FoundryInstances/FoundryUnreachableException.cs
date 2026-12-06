namespace Foundry.Infrastructure.FoundryInstances;

/// <summary>The Foundry instance did not answer within the timeout, or could not be reached at its address. Never carries the token.</summary>
public sealed class FoundryUnreachableException : Exception
{
    public FoundryUnreachableException(string address, Exception cause)
        : base(address, cause)
    {
    }

    public FoundryUnreachableException()
    {
    }

    public FoundryUnreachableException(string address)
        : base(address)
    {
    }

    /// <summary>The address of the instance that did not answer.</summary>
    public string Address => Message;
}
