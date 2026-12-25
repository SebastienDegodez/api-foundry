using System.Globalization;
using System.Text.RegularExpressions;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>What a character of a file of code is to its compiler, or to its interpreter.</summary>
internal enum CodeKind
{
    /// <summary>It runs.</summary>
    Code,

    /// <summary>It is left out.</summary>
    Comment,

    /// <summary>It is a value.</summary>
    Text,
}

/// <summary>
/// How the hostile proof reads the client Kiota writes in a language: where each text of the contract must be, what of a file is
/// a comment, a text or code, and the names Foundry passed.
/// </summary>
internal abstract partial class HostileCode
{
    public static HostileCode CSharp { get; } = new CSharpCode();

    public static HostileCode Python { get; } = new PythonCode();

    public static HostileCode Java { get; } = new JavaCode();

    /// <summary>The extension of a file of code: <c>.cs</c>.</summary>
    public abstract string Extension { get; }

    /// <summary>The characters that end a line for the compiler, and so a comment of one line.</summary>
    public abstract string EndsOfLine { get; }

    /// <summary>The file of the class of the client, where it is written and what names it as Foundry asked.</summary>
    public abstract (string File, string[] Declarations, string Named) Client { get; }

    /// <summary>The member of the enumeration that holds this literal, as the language writes it.</summary>
    public abstract string MemberOf(string literal);

    /// <summary>The file that holds a part of the contract: an operation (<c>notes.latest</c>) or a schema (<c>Note.status</c>).</summary>
    public abstract string FileOf(string part);

    /// <summary>The file as its compiler reads it, and what each of its characters is.</summary>
    public abstract (string Text, CodeKind[] Kinds) Read(string file);

    /// <summary>Each line of a text, by its place.</summary>
    public IEnumerable<(int Start, string Text)> LinesOf(string text)
    {
        var start = 0;
        for (var at = 0; at < text.Length; at++)
        {
            if (EndsOfLine.Contains(text[at], StringComparison.Ordinal))
            {
                yield return (start, text[start..at]);
                start = at + 1;
            }
        }
        yield return (start, text[start..]);
    }

    /// <summary>What a token opened by <paramref name="Open"/> is, up to <paramref name="Close"/>, or to the end of its line without one.</summary>
    protected sealed record Token(string Open, string? Close, CodeKind Kind);

    /// <summary>What each character is, the tokens looked for in this order; a text ends with its line when nothing closes it before, but for one of three quotes.</summary>
    protected CodeKind[] KindsOf(string text, params Token[] tokens)
    {
        var kinds = new CodeKind[text.Length];
        for (var at = 0; at < text.Length;)
        {
            var token = tokens.FirstOrDefault(token => string.CompareOrdinal(text, at, token.Open, 0, token.Open.Length) == 0);
            var end = token is null ? at + 1 : EndOf(token, text, at + token.Open.Length);
            Array.Fill(kinds, token?.Kind ?? CodeKind.Code, at, end - at);
            at = end;
        }
        return kinds;
    }

    private int EndOf(Token token, string text, int from)
    {
        var onOneLine = token.Close is null || token is { Kind: CodeKind.Text, Close.Length: 1 };
        for (var at = from; at < text.Length; at++)
        {
            if (token.Close is { } close && string.CompareOrdinal(text, at, close, 0, close.Length) == 0)
            {
                return at + close.Length;
            }
            if (onOneLine && EndsOfLine.Contains(text[at], StringComparison.Ordinal))
            {
                return at;
            }
            if (token.Kind == CodeKind.Text && text[at] == '\\')
            {
                at++;
            }
        }
        return text.Length;
    }

    /// <summary>The C# of Kiota writes a comment on its own line, <c>///</c>; every other line is code, whatever it holds.</summary>
    private sealed class CSharpCode : HostileCode
    {
        public override string Extension => ".cs";

        public override string EndsOfLine => "\n\r\u0085\u2028\u2029";

        public override (string File, string[] Declarations, string Named) Client =>
            ("HostileApiClient.cs", ["namespace HostileApi", "public partial class HostileApiClient "], "no class HostileApiClient in the namespace HostileApi");

        public override string MemberOf(string literal) => "[EnumMember(Value = " + literal + ")]";

        public override string FileOf(string part) => part switch
        {
            "notes.latest" => "Notes/Latest/LatestRequestBuilder.cs",
            "notes.first" => "Notes/First/FirstRequestBuilder.cs",
            "Note.status" => "Models/Note_status.cs",
            _ => "Models/" + part + ".cs",
        };

        public override (string Text, CodeKind[] Kinds) Read(string file)
        {
            var kinds = new CodeKind[file.Length];
            foreach (var (start, line) in LinesOf(file).Where(line => line.Text.TrimStart().StartsWith("//", StringComparison.Ordinal)))
            {
                Array.Fill(kinds, CodeKind.Comment, start, line.Length);
            }
            return (file, kinds);
        }
    }

    /// <summary>Python: a comment runs to the end of its line, a carriage return included; a docstring is a text.</summary>
    private sealed class PythonCode : HostileCode
    {
        public override string Extension => ".py";

        public override string EndsOfLine => "\n\r";

        public override (string File, string[] Declarations, string Named) Client =>
            ("hostile_api_client.py", ["class HostileApiClient("], "no class HostileApiClient in the package hostile_api");

        public override string MemberOf(string literal) => " = " + literal + ",";

        public override string FileOf(string part) => part switch
        {
            "notes.latest" => "notes/latest/latest_request_builder.py",
            "notes.first" => "notes/first/first_request_builder.py",
            "Note.status" => "models/note_status.py",
            "Note" => "models/note.py",
            _ => "models/author.py",
        };

        public override (string Text, CodeKind[] Kinds) Read(string file) => (file, KindsOf(file,
            new Token("#", null, CodeKind.Comment),
            new Token("\"\"\"", "\"\"\"", CodeKind.Text),
            new Token("'''", "'''", CodeKind.Text),
            new Token("\"", "\"", CodeKind.Text),
            new Token("'", "'", CodeKind.Text)));
    }

    /// <summary>Java: it reads its escapes <c>\u002a</c> before anything else, so that they may end a comment too.</summary>
    private sealed partial class JavaCode : HostileCode
    {
        public override string Extension => ".java";

        public override string EndsOfLine => "\n\r";

        public override (string File, string[] Declarations, string Named) Client =>
            ("HostileApiClient.java", ["package generated.hostileapi;", "public class HostileApiClient "], "no class HostileApiClient in the package generated.hostileapi");

        public override string MemberOf(string literal) => "(" + literal + ")";

        public override string FileOf(string part) => part switch
        {
            "notes.latest" => "notes/latest/LatestRequestBuilder.java",
            "notes.first" => "notes/first/FirstRequestBuilder.java",
            "Note.status" => "models/NoteStatus.java",
            _ => "models/" + part + ".java",
        };

        public override (string Text, CodeKind[] Kinds) Read(string file)
        {
            var read = Escape().Replace(file, escape => escape.Groups["code"] is { Success: true, Value: var code }
                ? ((char)int.Parse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString()
                : escape.Value);
            return (read, KindsOf(read,
                new Token("/*", "*/", CodeKind.Comment),
                new Token("//", null, CodeKind.Comment),
                new Token("\"", "\"", CodeKind.Text),
                new Token("'", "'", CodeKind.Text)));
        }

        /// <summary>An escaped backslash, which begins no escape of a character, or such an escape.</summary>
        [GeneratedRegex(@"\\\\|\\u+(?<code>[0-9a-fA-F]{4})", RegexOptions.CultureInvariant)]
        private static partial Regex Escape();
    }
}
