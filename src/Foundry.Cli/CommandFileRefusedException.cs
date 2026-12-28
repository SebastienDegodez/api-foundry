namespace Foundry.Cli;

/// <summary>A file a Foundry instance command reads or writes cannot be: its message is the path as the person wrote it.</summary>
internal sealed class CommandFileRefusedException : IOException
{
    public CommandFileRefusedException(string path, Exception cause)
        : base(path, cause)
    {
    }

    public CommandFileRefusedException()
    {
    }

    public CommandFileRefusedException(string path)
        : base(path)
    {
    }
}
