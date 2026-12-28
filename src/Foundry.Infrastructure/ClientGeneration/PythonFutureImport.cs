namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The line <c>from __future__ import annotations</c> of the modules Kiota writes in Python. Python refuses a module where any other import comes
/// before it, and Kiota sorts it among the others: in the invariant culture, after <c>import datetime</c>, so that a client with a date
/// could not be imported. It is put first here, as the check « Code généré intact » of an SDK repository does (<c>sdk/python/generate.sh</c>).
/// </summary>
internal static class PythonFutureImport
{
    private const string Line = "from __future__ import annotations";

    /// <summary>Puts the line first in each module under this folder that has it.</summary>
    public static async Task LeadAsync(string folder, CancellationToken cancellationToken)
    {
        foreach (var module in Directory.EnumerateFiles(folder, "*.py", SearchOption.AllDirectories))
        {
            var written = await File.ReadAllTextAsync(module, cancellationToken);
            var led = Led(written);
            if (led != written)
            {
                await File.WriteAllTextAsync(module, led, cancellationToken);
            }
        }
    }

    /// <summary>The module with the line first, every other one kept in its order.</summary>
    internal static string Led(string module)
    {
        var lines = module.Split('\n').ToLookup(line => line.TrimEnd('\r') == Line);
        return string.Join('\n', lines[true].Take(1).Concat(lines[false]));
    }
}
