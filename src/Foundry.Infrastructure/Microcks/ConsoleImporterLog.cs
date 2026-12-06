namespace Foundry.Infrastructure.Microcks;

/// <summary>The warnings of the reader of Microcks, on the standard error.</summary>
public sealed class ConsoleImporterLog : IImporterLog
{
    public void Warn(string message) => Console.Error.WriteLine("WARNING " + message);
}
