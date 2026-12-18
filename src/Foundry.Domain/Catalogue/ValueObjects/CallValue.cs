using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A value of the request of a verified example, as the call of a migration guide writes it in C# (FR-304, FR-410): a
/// text, a literal (a number, <c>true</c>, <c>false</c>, <c>null</c>), an object or a list, each written as the .NET
/// client of Kiota takes it.
/// </summary>
public abstract record CallValue
{
    private const string Indentation = "    ";

    /// <summary>The value written in C#, its inner lines indented once more than <paramref name="depth"/>.</summary>
    internal abstract string Written(int depth);

    /// <summary>The lines of an initializer, <c>new()</c> then one entry per line between braces; <c>new()</c> alone when empty.</summary>
    private protected static string Initializer(IReadOnlyList<string> entries, int depth) =>
        entries.Count == 0
            ? "new()"
            : new StringBuilder("new()\n").Append(Indent(depth)).Append("{\n")
                .AppendJoin(string.Empty, entries.Select(entry => Indent(depth + 1) + entry + ",\n"))
                .Append(Indent(depth)).Append('}').ToString();

    private static string Indent(int depth) => string.Concat(Enumerable.Repeat(Indentation, depth));
}

/// <summary>A text of the example, written as a C# string literal.</summary>
public sealed record CallText(string Text) : CallValue
{
    internal override string Written(int depth) => Quoted(Text);

    /// <summary>A C# string literal of this text: its quotes, backslashes and control characters escaped.</summary>
    internal static string Quoted(string text) =>
        "\"" + string.Concat(text.Select(Escaped)) + "\"";

    private static string Escaped(char character) => character switch
    {
        '"' => "\\\"",
        '\\' => "\\\\",
        '\n' => "\\n",
        '\r' => "\\r",
        '\t' => "\\t",
        _ when char.IsControl(character) => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
        _ => character.ToString(),
    };
}

/// <summary>A number, <c>true</c>, <c>false</c> or <c>null</c> of the example, written as it is.</summary>
public sealed record CallLiteral(string Text) : CallValue
{
    internal override string Written(int depth) => Text;
}

/// <summary>A list of the example, written as a collection initializer of the list Kiota declares.</summary>
public sealed record CallList(ValueList<CallValue> Items) : CallValue
{
    internal override string Written(int depth) => Initializer([.. Items.Select(item => item.Written(depth + 1))], depth);
}

/// <summary>One member of an object of the example: its name in the JSON, and its value.</summary>
public sealed record CallMember(string Name, CallValue Value)
{
    /// <summary>The member written as Kiota names its property: <c>MerchantReference = "CHK-20931"</c>.</summary>
    internal string Written(int depth) => KiotaNames.Property(Name) + " = " + Value.Written(depth);
}
