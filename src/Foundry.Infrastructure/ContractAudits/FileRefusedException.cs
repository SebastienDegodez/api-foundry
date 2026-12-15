namespace Foundry.Infrastructure.ContractAudits;

/// <summary>A file the command line reads or writes cannot be: its message is the path as the person wrote it.</summary>
internal sealed class FileRefusedException : IOException
{
    public FileRefusedException(string path, Exception cause)
        : base(path, cause)
    {
    }

    public FileRefusedException()
    {
    }

    public FileRefusedException(string path)
        : base(path)
    {
    }
}
