using System.Globalization;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads what one <c>.proto</c> file declares, in proto2 or in proto3, once from its start to its end. It refuses a file <c>protoc</c> would
/// refuse for its form, one written in an edition, whose features this reader does not know, and a group of proto2: what is not read
/// whole is never compared. The options are skipped but <c>deprecated</c> and <c>json_name</c>, and the extensions.
/// </summary>
internal sealed class ProtoFileReader
{
    /// <summary>The messages a file nests within one another at most, as in its descriptor.</summary>
    private const int Deepest = 100;

    /// <summary>The highest number a field may bear, and an enumeration a value.</summary>
    private const long LastField = 536_870_911;

    private const long LastValue = int.MaxValue;

    private readonly ProtoTokens tokens;
    private ProtoToken current;
    private bool proto3;

    private ProtoFileReader(string text)
    {
        tokens = new ProtoTokens(text);
        current = tokens.Next();
    }

    internal static ProtoFile Of(string text) => new ProtoFileReader(text).File();

    private ProtoFile File()
    {
        var package = string.Empty;
        var types = new Declared();
        var services = new List<ProtoService>();
        while (current.Word is not ProtoWord.End)
        {
            if (IsDeclared(types, 0))
            {
                continue;
            }

            switch (Name())
            {
                case "syntax":
                    Expect('=');
                    proto3 = Quoted() is var syntax && syntax is "proto2" or "proto3" ? syntax == "proto3" : throw Refused();
                    Expect(';');
                    break;
                case "package":
                    package = Name();
                    Expect(';');
                    break;
                case "import" or "option":
                    SkipStatement();
                    break;
                case "extend":
                    SkipStatement();
                    break;
                case "service":
                    services.Add(Service());
                    break;
                default:
                    throw Refused();
            }
        }

        return new ProtoFile(package, types.Messages, types.Enumerations, services);
    }

    /// <summary>Reads a message, an enumeration or an empty statement, wherever one may stand; tells whether there was one.</summary>
    private bool IsDeclared(Declared types, int depth)
    {
        if (current.Is(';'))
        {
            Advance();
            return true;
        }

        // « message » and « enum » may also name the type of a field: a name then follows, but never a brace after it.
        return current is { Word: ProtoWord.Name, Text: "message" or "enum" } && Type(types, depth);
    }

    private bool Type(Declared types, int depth)
    {
        if (depth >= Deepest)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }

        if (Name() == "message")
        {
            types.Messages.Add(Message(depth + 1));
            return true;
        }

        types.Enumerations.Add(Enumeration());
        return true;
    }

    private ProtoMessage Message(int depth)
    {
        var name = Name();
        var types = new Declared();
        var fields = new List<ProtoField>();
        var remarks = new Remarks();
        Expect('{');
        while (!Ends())
        {
            if (IsDeclared(types, depth))
            {
                continue;
            }

            switch (current.Text)
            {
                case "option":
                    remarks.Deprecated |= Option();
                    break;
                case "reserved":
                    Reserved(remarks.Reserved, LastField);
                    break;
                case "extensions" or "extend":
                    Advance();
                    SkipStatement();
                    break;
                case "oneof":
                    Choice(fields);
                    break;
                default:
                    fields.Add(Field(null));
                    break;
            }
        }

        return new ProtoMessage(name, Distinct(fields, field => field.Name), new(remarks.Reserved, remarks.Deprecated), types.Messages, types.Enumerations);
    }

    private void Choice(List<ProtoField> fields)
    {
        Advance();
        var name = Name();
        Expect('{');
        while (!Ends())
        {
            if (current.Text == "option")
            {
                Option();
            }
            else if (current.Is(';'))
            {
                Advance();
            }
            else
            {
                fields.Add(Field(name));
            }
        }
    }

    private ProtoField Field(string? choice)
    {
        var label = proto3 ? ProtoLabel.Single : ProtoLabel.Optional;
        var type = Name();
        if (type is "optional" or "repeated" or "required" && current.Word is ProtoWord.Name)
        {
            label = Enum.Parse<ProtoLabel>(type, ignoreCase: true);
            type = Name();
        }

        string? keys = null;
        if (type == "map" && current.Is('<'))
        {
            (keys, type, label) = (Keys(), Name(), ProtoLabel.Repeated);
            Expect('>');
        }

        var name = Name();
        Expect('=');
        var number = Number();
        var options = Options();
        // A group of proto2 opens a brace here: Expect refuses it.
        Expect(';');
        return new ProtoField(name, number, type, label) { Keys = keys, Choice = choice, Deprecated = options.Deprecated, GivenJsonName = options.JsonName };
    }

    private string Keys()
    {
        Expect('<');
        var keys = Name();
        Expect(',');
        return keys;
    }

    private ProtoEnumeration Enumeration()
    {
        var name = Name();
        var values = new List<ProtoValue>();
        var remarks = new Remarks();
        Expect('{');
        while (!Ends())
        {
            if (current.Is(';'))
            {
                Advance();
            }
            else if (current.Text == "option")
            {
                remarks.Deprecated |= Option();
            }
            else if (current.Text == "reserved")
            {
                Reserved(remarks.Reserved, LastValue);
            }
            else
            {
                values.Add(Value());
            }
        }

        return new ProtoEnumeration(name, Distinct(values, value => value.Name), new(remarks.Reserved, remarks.Deprecated));
    }

    private ProtoValue Value()
    {
        var name = Name();
        Expect('=');
        var value = new ProtoValue(name, Number(), Options().Deprecated);
        Expect(';');
        return value;
    }

    private ProtoService Service()
    {
        var name = Name();
        var methods = new List<ProtoMethod>();
        Expect('{');
        while (!Ends())
        {
            if (current.Is(';'))
            {
                Advance();
            }
            else if (current.Text == "option")
            {
                Option();
            }
            else
            {
                methods.Add(Method());
            }
        }

        return new ProtoService(name, Distinct(methods, method => method.Name));
    }

    private ProtoMethod Method()
    {
        Expect("rpc");
        var name = Name();
        var sent = Exchange();
        Expect("returns");
        var received = Exchange();
        return new ProtoMethod(name, sent, received, MethodOptions());
    }

    private ProtoExchange Exchange()
    {
        Expect('(');
        var type = Name();
        var stream = type == "stream" && current.Word is ProtoWord.Name;
        var exchange = new ProtoExchange(stream ? Name() : type, stream);
        Expect(')');
        return exchange;
    }

    private bool MethodOptions()
    {
        if (!current.Is('{'))
        {
            Expect(';');
            return false;
        }

        Advance();
        var deprecated = false;
        while (!Ends())
        {
            if (current.Is(';'))
            {
                Advance();
            }
            else
            {
                deprecated |= Option();
            }
        }

        return deprecated;
    }

    /// <summary>Skips an option written as a statement; tells whether it says that what holds it is deprecated.</summary>
    private bool Option()
    {
        Expect("option");
        var named = current.Text == "deprecated";
        Advance();
        if (!named || !current.Is('='))
        {
            SkipStatement();
            return false;
        }

        Advance();
        var deprecated = current.Text == "true";
        SkipStatement();
        return deprecated;
    }

    /// <summary>Skips the options in brackets, if any; tells whether they say that what they follow is deprecated, and the name they give it in JSON.</summary>
    private (bool Deprecated, string? JsonName) Options()
    {
        if (!current.Is('['))
        {
            return default;
        }

        var deprecated = false;
        string? jsonName = null;
        var depth = 0;
        var (before, last) = (ProtoToken.End, ProtoToken.End);
        do
        {
            deprecated |= depth == 1 && before.Text == "deprecated" && last.Is('=') && current.Text == "true";
            jsonName = depth == 1 && before.Text == "json_name" && last.Is('=') ? current.Text : jsonName;
            depth += Depth();
            (before, last) = (last, current);
            Advance();
        }
        while (depth > 0);
        return (deprecated, jsonName);
    }

    private void Reserved(List<string> reserved, long last)
    {
        do
        {
            Advance();
            if (IsReservedName())
            {
                Advance();
                continue;
            }

            var first = Number();
            if (current.Text != "to")
            {
                reserved.Add(Text(first));
                continue;
            }

            Advance();
            var end = current.Text == "max" ? last : Number();
            Advance(current.Text == "max");
            reserved.Add(first <= end ? $"{Text(first)} to {Text(end)}" : throw Refused());
        }
        while (current.Is(','));
        Expect(';');
    }

    /// <summary>A name reserved, between quotes: names are not compared, a field that takes one again is told by its number.</summary>
    private bool IsReservedName() => current.Word is ProtoWord.Quoted;

    /// <summary>Skips what is left of a statement: up to its semicolon, or to the end of what it opened.</summary>
    private void SkipStatement()
    {
        var depth = 0;
        while (depth > 0 || !(current.Is(';') || current.Is('}')))
        {
            depth += Depth();
            var closed = current.Is('}') && depth == 0;
            Advance();
            if (closed && !current.Is(';'))
            {
                return;
            }
        }

        Expect(';');
    }

    /// <summary>What the current word opens or closes; the end of the file closes nothing.</summary>
    private int Depth()
    {
        if (current.Word is ProtoWord.End)
        {
            throw Refused();
        }

        if (current.Is('{') || current.Is('['))
        {
            return 1;
        }

        return current.Is('}') || current.Is(']') ? -1 : 0;
    }

    /// <summary>Whether the brace that opened the current declaration closes here.</summary>
    private bool Ends()
    {
        if (!current.Is('}'))
        {
            return false;
        }

        Advance();
        return true;
    }

    private string Name()
    {
        var name = current.Word is ProtoWord.Name && !char.IsAsciiDigit(current.Text[0]) ? current.Text : throw Refused();
        Advance();
        return GrpcDeclaredTypes.Checked(name);
    }

    private string Quoted()
    {
        var text = current.Word is ProtoWord.Quoted ? current.Text : throw Refused();
        Advance();
        return text;
    }

    private long Number()
    {
        var negative = current.Is('-');
        Advance(negative);
        var number = NumberOf(current.Text) ?? throw Refused();
        Advance();
        return negative ? -number : number;
    }

    /// <summary>A number as a <c>.proto</c> file writes it, in decimal, in octal after a zero or in hexadecimal after <c>0x</c>; none for another text or one no field may bear.</summary>
    private static long? NumberOf(string text)
    {
        try
        {
            var number = text switch
            {
                ['0', 'x' or 'X', .. var hexadecimal] => uint.Parse(hexadecimal, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture),
                ['0', _, ..] => Convert.ToInt64(text, 8),
                _ => long.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture),
            };
            return number is >= 0 and <= LastValue + 1 ? number : null;
        }
        catch (Exception notANumber) when (notANumber is FormatException or OverflowException or ArgumentException)
        {
            return null;
        }
    }

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>These parts, none of which may bear the name of another one.</summary>
    private static List<T> Distinct<T>(List<T> parts, Func<T, string> nameOf) =>
        parts.DistinctBy(nameOf, StringComparer.Ordinal).Count() == parts.Count ? parts : throw Refused();

    private void Expect(char sign) => Advance(current.Is(sign) ? true : throw Refused());

    private void Expect(string word) => Advance(current is { Word: ProtoWord.Name } && current.Text == word ? true : throw Refused());

    private void Advance(bool present = true)
    {
        if (present)
        {
            current = tokens.Next();
        }
    }

    private static ContractNotReadableException Refused() => new();

    /// <summary>The types a file or a message declares.</summary>
    private sealed record Declared
    {
        internal List<ProtoMessage> Messages { get; } = [];

        internal List<ProtoEnumeration> Enumerations { get; } = [];
    }

    private sealed class Remarks
    {
        internal List<string> Reserved { get; } = [];

        internal bool Deprecated { get; set; }
    }
}
