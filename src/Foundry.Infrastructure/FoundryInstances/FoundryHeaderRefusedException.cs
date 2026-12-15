namespace Foundry.Infrastructure.FoundryInstances;

/// <summary>
/// The token or the team space holds a control character, which would add headers to the request. The message never holds the
/// value: it is a secret.
/// </summary>
internal sealed class FoundryHeaderRefusedException : Exception
{
    public FoundryHeaderRefusedException(string what)
        : base("The " + what + " holds a control character")
    {
    }

    public FoundryHeaderRefusedException()
        : this("header value")
    {
    }

    public FoundryHeaderRefusedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
