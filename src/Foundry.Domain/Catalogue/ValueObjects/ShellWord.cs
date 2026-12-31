namespace Foundry.Domain.Catalogue;

/// <summary>A text as one word of a command, which no shell reads anything into: between single quotes, each quote it holds written apart.</summary>
internal static class ShellWord
{
    internal static string Of(string text) => "'" + text.Replace("'", @"'\''", StringComparison.Ordinal) + "'";
}
