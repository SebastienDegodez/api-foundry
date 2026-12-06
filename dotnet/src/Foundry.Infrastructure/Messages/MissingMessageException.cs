namespace Foundry.Infrastructure.Messages;

/// <summary>A message the bundle does not have, where the command line cannot do without it (Java's <c>MissingResourceException</c>).</summary>
public sealed class MissingMessageException : Exception
{
    public MissingMessageException(string key)
        : base("Can't find resource for bundle java.util.PropertyResourceBundle, key " + key)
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
