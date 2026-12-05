namespace Foundry.UnitTest.ContractAudits;

/// <summary>The files the audit tests read: reference contracts, schema and golden outputs, copied beside the test assembly.</summary>
internal static class Resources
{
    public static string Read(string relative) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractAudits", relative));
}
