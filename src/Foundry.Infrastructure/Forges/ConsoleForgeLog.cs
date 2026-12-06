namespace Foundry.Infrastructure.Forges;

/// <summary>The messages of the forge gateways, on the standard error.</summary>
public sealed class ConsoleForgeLog : IForgeLog
{
    public void Info(string message) => Console.Error.WriteLine("INFO " + message);

    public void Warn(string message) => Console.Error.WriteLine("WARNING " + message);
}
