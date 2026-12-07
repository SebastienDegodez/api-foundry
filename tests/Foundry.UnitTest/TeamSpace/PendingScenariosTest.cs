namespace Foundry.UnitTest.TeamSpace;

public sealed class PendingScenariosTest
{
    private static readonly string[] Features = [.. Directory.GetFiles(AppContext.BaseDirectory, "*.feature.copy", SearchOption.AllDirectories)];
}
