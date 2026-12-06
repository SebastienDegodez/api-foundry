namespace Foundry.UnitTest.SharedKernel;

/// <summary>Java <c>String.split(",")</c> followed by <c>trim</c>: the trailing empty entries are dropped, an unsplit text stays whole.</summary>
internal static class JavaSplit
{
    internal static List<string> CommaNames(string list)
    {
        var parts = list.Split(',').ToList();
        if (parts.Count > 1)
        {
            while (parts.Count > 0 && parts[^1].Length == 0)
            {
                parts.RemoveAt(parts.Count - 1);
            }
        }
        return [.. parts.Select(name => name.Trim())];
    }
}
