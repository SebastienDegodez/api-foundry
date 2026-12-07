namespace Foundry.Infrastructure.Messages;

/// <summary>A message the bundle does not have, where the command line cannot do without it.</summary>
public sealed class MissingMessageException : Exception
{
    public MissingMessageException(string key)
        : base("no message has the key " + key)
    {
    }

    public MissingMessageException()
        : this(string.Empty)
    {
    }

    public MissingMessageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
