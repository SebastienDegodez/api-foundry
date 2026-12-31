using System.Text;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the comments of one <c>.proto</c> file, once from its start to its end and without recursion: it cuts the text into statements, each
/// ended by <c>;</c> or opened by a brace, and tells of each nothing but what it names. A text <c>protoc</c> would refuse gives what was read of it.
/// </summary>
internal sealed class ProtoCommentReader(string text, ProtoComments found)
{
    /// <summary>The messages a file nests within one another at most, as in its descriptor.</summary>
    private const int Deepest = 100;

    /// <summary>The characters of the full name of what holds a part at most, as in its descriptor.</summary>
    private const int LongestName = 500;

    private readonly Stack<Scope> scopes = new();
    private readonly StringBuilder above = new();
    private string package = string.Empty;
    private int position;
    private int line = 1;
    private int aboveEnds = -1;
    private bool aboveIsOfLines;
    private Statement? statement;
    private int lastSign;
    private (string Holder, string Name)? ended;

    private enum Kind
    {
        /// <summary>A message, or an exclusive choice in it: it holds fields.</summary>
        Fields,

        /// <summary>An enumeration.</summary>
        Values,
        Service,
        Other,
    }

    internal void Read()
    {
        while (position < text.Length && scopes.Count <= Deepest)
        {
            ReadNext();
        }
    }

    private void ReadNext()
    {
        var character = text[position];
        if (char.IsWhiteSpace(character))
        {
            line += character == '\n' ? 1 : 0;
            position++;
        }
        else if (IsAt("//"))
        {
            var end = text.IndexOf('\n', position) is >= 0 and var next ? next : text.Length;
            Comment(text[(position + 2)..end].TrimStart('/').Trim(), end, ofLines: true);
        }
        else if (IsAt("/*"))
        {
            var end = text.IndexOf("*/", position + 2, StringComparison.Ordinal) is >= 0 and var next ? next : text.Length;
            Comment(Inside(text[(position + 2)..end]), Math.Min(end + 2, text.Length), ofLines: false);
        }
        else
        {
            ReadToken(character);
        }
    }

    private bool IsAt(string start) => string.CompareOrdinal(text, position, start, 0, start.Length) == 0;

    /// <summary>The lines of a block comment without the star that starts each.</summary>
    private static string Inside(string block) => string.Join('\n', block.Split('\n').Select(written => written.Trim().TrimStart('*').Trim())).Trim();

    private void Comment(string comment, int end, bool ofLines)
    {
        var starts = line;
        line += text.AsSpan(position, end - position).Count('\n');
        position = end;
        if (statement is not null)
        {
            return;
        }

        if (starts == lastSign && !IsBeforeAPart())
        {
            Follows(comment);
            return;
        }

        if (!ofLines || !aboveIsOfLines || aboveEnds != starts - 1)
        {
            above.Clear();
        }

        above.Append(above.Length > 0 ? "\n" : string.Empty).Append(comment);
        (aboveEnds, aboveIsOfLines) = (line, ofLines);
    }

    /// <summary>
    /// Whether a part starts right after the comment just read, on the line where it ends: the comment is of that part, which it is written
    /// against. <c>protoc</c> takes it for neither part.
    /// </summary>
    private bool IsBeforeAPart()
    {
        var next = position;
        while (next < text.Length && text[next] != '\n' && char.IsWhiteSpace(text[next]))
        {
            next++;
        }

        return next < text.Length && text[next] is not ('\n' or '}' or '/');
    }

    /// <summary>A comment that ends the line of a part is of this part, never of the next one.</summary>
    private void Follows(string comment)
    {
        if (ended is { } part)
        {
            found.Add(part.Holder, part.Name, comment);
        }
    }

    private void ReadToken(char character)
    {
        if (statement is null)
        {
            statement = new Statement(aboveEnds >= line - 1 ? above.ToString().Trim() : string.Empty);
            above.Clear();
            (aboveEnds, ended) = (-1, null);
        }

        if (character is '"' or '\'')
        {
            SkipQuoted(character);
        }
        else if (IsOfName(character))
        {
            var start = position;
            while (position < text.Length && IsOfName(text[position]))
            {
                position++;
            }

            statement.Named(text[start..position]);
        }
        else
        {
            position++;
            lastSign = line;
            Sign(character, statement);
        }
    }

    private static bool IsOfName(char character) => char.IsLetterOrDigit(character) || character is '_' or '.';

    private void SkipQuoted(char quote)
    {
        for (position++; position < text.Length && text[position] != quote && text[position] != '\n'; position++)
        {
            position += text[position] == '\\' ? 1 : 0;
        }

        position = Math.Min(position + (position < text.Length && text[position] == quote ? 1 : 0), text.Length);
    }

    private void Sign(char sign, Statement read)
    {
        if (read.IsWithinOptions(sign))
        {
            return;
        }

        switch (sign)
        {
            case ';':
                Ended(read);
                statement = null;
                break;
            case '{':
                Opened(read);
                statement = null;
                break;
            case '}':
                scopes.TryPop(out _);
                statement = null;
                break;
        }
    }

    private void Ended(Statement read)
    {
        if (scopes.Count == 0 && read.First == "package")
        {
            package = read.Second ?? string.Empty;
        }
        else if (scopes.TryPeek(out var scope) && scope.Holder is { } holder && read.PartOf(scope.Kind) is { } name)
        {
            Said(holder, name, read);
        }
    }

    private void Opened(Statement read)
    {
        var holder = scopes.TryPeek(out var scope) ? scope.Holder : package;
        var kind = read.First switch
        {
            "message" or "oneof" => Kind.Fields,
            "enum" => Kind.Values,
            "service" => Kind.Service,
            _ => Kind.Other,
        };
        if (holder is not null && read is { Second: { } name, First: not ("oneof" or "option" or "extend") } && (kind != Kind.Other || read.First == "rpc"))
        {
            Said(holder, name, read);
        }

        var full = read.First == "oneof" ? holder : Under(holder, read.Second);
        scopes.Push(new Scope(kind, kind == Kind.Other ? null : full));
    }

    /// <summary>The full name of a type within this one; none when it is longer than any its descriptor holds.</summary>
    private static string? Under(string? holder, string? name) => holder is null || name is null || holder.Length + name.Length >= LongestName ? null
        : holder.Length == 0 ? name
        : holder + "." + name;

    private void Said(string holder, string name, Statement read)
    {
        found.Add(holder, name, read.Above);
        ended = (holder, name);
    }

    /// <summary>What a brace opened: what it holds, and its full name, none when nothing it holds is described.</summary>
    private readonly record struct Scope(Kind Kind, string? Holder);

    /// <summary>A statement as it is read: the comment above it, its first two names, and the one before its equal sign.</summary>
    private sealed class Statement(string above)
    {
        private string? last;
        private bool valued;
        private int options;

        internal string Above { get; } = above;

        internal string? First { get; private set; }

        internal string? Second { get; private set; }

        internal void Named(string name)
        {
            if (valued || options > 0)
            {
                return;
            }

            Second = First is null ? null : Second ?? name;
            First ??= name;
            last = name;
        }

        /// <summary>Whether this sign belongs to the options of the statement, or to the value of an option, which may hold any other.</summary>
        internal bool IsWithinOptions(char sign)
        {
            valued |= options == 0 && sign == '=';
            var opens = sign == '[' || (sign == '{' && (options > 0 || (valued && First == "option")));
            var closes = options > 0 && sign is ']' or '}';
            options += opens ? 1 : closes ? -1 : 0;
            return opens || closes || options > 0;
        }

        /// <summary>The name of the part this statement gives to what holds it; none when it gives none.</summary>
        internal string? PartOf(Kind kind) => kind switch
        {
            Kind.Service => First == "rpc" ? Second : null,
            Kind.Values => valued && Second is null ? First : null,
            // Fields: nothing else holds a part.
            _ => valued && First != "option" && Second is not null ? last : null,
        };
    }
}
