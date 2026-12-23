using System.Text.RegularExpressions;

namespace Foundry.Cli;

/// <summary>
/// A word of a command to copy as a shell reads it: as it is, or between single quotes when it holds a character a shell
/// would read (the name of an API is free: <c>Order API</c>). The page writes its commands the same way
/// (<c>webui/src/shared/kernel/shell.ts</c>).
/// </summary>
internal static partial class ShellWord
{
    public static string Of(string word) => Plain().IsMatch(word) ? word : "'" + word.Replace("'", @"'\''", StringComparison.Ordinal) + "'";

    [GeneratedRegex(@"\A[A-Za-z0-9_@%+:,./-][A-Za-z0-9_@%+=:,./-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Plain();
}
