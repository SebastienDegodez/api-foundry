using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The C# code Kiota wrote for a client, read back (FR-505): what it named each operation, type, property and value of the
/// contract. Each name of the contract is read where Kiota writes it beside its own (<c>{ "customerId", n =&gt; { CustomerId = …</c>,
/// <c>[EnumMember(Value = "PENDING")]</c>), so that no rule of naming is guessed. It only reads lines Kiota writes, one type per
/// file: a text of the contract is in a comment or a string, never at the start of such a line.
/// </summary>
internal sealed partial class KiotaCode
{
    private const RegexOptions Lines = RegexOptions.Multiline | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;

    private readonly Dictionary<string, KiotaType> types;

    private KiotaCode(Dictionary<string, string> files)
    {
        Files = files;
        types = files.Values.SelectMany(KiotaType.In).GroupBy(type => type.Name).ToDictionary(same => same.Key, same => same.First());
    }

    /// <summary>The C# files, by their path in the folder of the client.</summary>
    public IReadOnlyDictionary<string, string> Files { get; }

    public IReadOnlyCollection<KiotaType> Types => types.Values;

    public static async Task<KiotaCode> ReadAsync(string folder, CancellationToken cancellationToken)
    {
        var files = new Dictionary<string, string>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
        {
            files[Path.GetRelativePath(folder, file)] = await File.ReadAllTextAsync(file, cancellationToken);
        }
        return new KiotaCode(files);
    }

    /// <summary>The type of this full name (<c>AcmeOrders.Models.Order</c>).</summary>
    public KiotaType? Type(string? name) => name is not null && types.TryGetValue(name, out var type) ? type : null;

    /// <summary>The builder of the requests to this path (<c>/orders/{orderId}</c>), whatever Kiota calls its parameters.</summary>
    public KiotaType? BuilderOf(string path) => types.Values.FirstOrDefault(type => type.Path is { } own && Unnamed(own) == Unnamed(path));

    /// <summary>The type that holds the property of this name of the contract, itself or one it derives from.</summary>
    public (KiotaType Holder, KiotaMember Member)? Property(KiotaType? type, string wire)
    {
        for (var (holder, seen) = (type, new HashSet<KiotaType>()); holder is not null && seen.Add(holder); holder = Type(holder.Base))
        {
            if (holder.Property(wire) is { } member)
            {
                return (holder, member);
            }
        }
        return null;
    }

    /// <summary>The types this one leads to, itself included.</summary>
    public IReadOnlyCollection<KiotaType> Reached(string? name)
    {
        var reached = new HashSet<KiotaType>();
        var next = new Queue<string?>([name]);
        while (next.TryDequeue(out var current))
        {
            if (Type(current) is { } type && reached.Add(type))
            {
                type.Members.ToList().ForEach(member => next.Enqueue(member.Type));
            }
        }
        return reached;
    }

    /// <summary>The types that derive from this one, near or far, itself included.</summary>
    public IReadOnlyCollection<KiotaType> Derived(KiotaType type) => [.. types.Values.Where(other => Bases(other).Contains(type.Name))];

    private static string Unnamed(string path) => Parameter().Replace(path, "{}");

    private HashSet<string> Bases(KiotaType type)
    {
        var bases = new HashSet<string>();
        for (var current = type; current is not null && bases.Add(current.Name); current = Type(current.Base))
        {
        }
        return bases;
    }

    /// <summary>A type of the client: its full and simple names, the type it derives from, the path a builder requests, and its text.</summary>
    internal sealed partial record KiotaType(string Name, string Simple, string? Base, string? Path, IReadOnlyList<KiotaMember> Members, string Text)
    {
        /// <summary>The types of a file: the one Kiota writes it for, then those nested in it, each holding the text up to the next.</summary>
        public static IEnumerable<KiotaType> In(string text)
        {
            var space = Namespace().Match(text).Groups["name"].Value;
            var starts = Declaration().Matches(text).ToList();
            return starts.Select((start, rank) =>
            {
                var own = text[start.Index..(rank + 1 < starts.Count ? starts[rank + 1].Index : text.Length)];
                var simple = start.Groups["name"].Value;
                return new KiotaType(space + "." + simple, simple, Global().Match(start.Groups["bases"].Value) is { Success: true } parent ? parent.Groups["name"].Value : null, PathOf(own), MembersOf(own), own);
            });
        }

        public KiotaMember? Property(string wire) => Members.FirstOrDefault(member => member.Wire == wire);

        /// <summary>The type of the body of this method (<c>PostAsync</c>), by its full name.</summary>
        public string? BodyOf(string method) => Named(Regex.Match(Text, @"^\s*public async Task.*? " + Regex.Escape(method) + @"\((?<type>[^,()]*) body,", Lines));

        /// <summary>The type of the answer of this method, or of the error this status throws.</summary>
        public string? AnswerOf(string method, string status) =>
            Named(Regex.Match(Text, @"\{ """ + Regex.Escape(status) + @""", (?<type>[\w.:]+)\.CreateFromDiscriminatorValue \}", Lines))
            ?? (status.StartsWith('2') ? Named(Regex.Match(Text, @"^\s*public async Task<(?<type>.*)> " + Regex.Escape(method) + @"\(", Lines)) : null);

        private static string? Named(Match match) => Global().Match(match.Groups["type"].Value) is { Success: true } named ? named.Groups["name"].Value : null;

        /// <summary>The path the first template of a builder requests, without its query: <c>{+baseurl}/orders/{orderId}{?limit}</c>.</summary>
        private static string? PathOf(string text)
        {
            var template = Template().Match(text);
            return template.Success ? Uri.UnescapeDataString(template.Groups["path"].Value) : null;
        }

        private static List<KiotaMember> MembersOf(string text)
        {
            var wires = Deserializer().Matches(text).GroupBy(match => match.Groups["name"].Value).ToDictionary(same => same.Key, same => Unescaped(same.First().Groups["wire"].Value));
            var properties = Accessor().Matches(text).Select(match =>
            {
                var name = match.Groups["name"].Value;
                var wire = match.Groups["query"] is { Success: true } query ? Uri.UnescapeDataString(query.Value) : wires.GetValueOrDefault(name, name);
                return new KiotaMember(wire, name, Global().Match(match.Groups["type"].Value) is { Success: true } type ? type.Groups["name"].Value : null);
            });
            var values = Value().Matches(text).Select(match => new KiotaMember(Unescaped(match.Groups["wire"].Value), match.Groups["name"].Value, null));
            return [.. properties.Concat(values).DistinctBy(member => member.Name)];
        }

        private static string Unescaped(string literal) => literal.Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\\\", "\\", StringComparison.Ordinal);
    }

    /// <summary>A property of a type, or a value of an enumeration: its name in the contract, the one Kiota gave it, and its type when the client defines it.</summary>
    internal sealed record KiotaMember(string Wire, string Name, string? Type);

    [GeneratedRegex(@"\{[^}]*\}", RegexOptions.CultureInvariant)]
    private static partial Regex Parameter();

    [GeneratedRegex(@"^namespace (?<name>[\w.]+)", Lines)]
    private static partial Regex Namespace();

    [GeneratedRegex(@"^\s*public (?:partial class|enum) (?<name>\w+)(?: : (?<bases>.*))?", Lines)]
    private static partial Regex Declaration();

    [GeneratedRegex(@"global::(?<name>[\w.]+)", RegexOptions.CultureInvariant)]
    private static partial Regex Global();

    [GeneratedRegex(@"base\(requestAdapter, ""\{\+baseurl\}(?<path>/(?:[^""{]|\{[^?""])*)", RegexOptions.CultureInvariant)]
    private static partial Regex Template();

    [GeneratedRegex(@"^\s*\{ ""(?<wire>(?:[^""\\]|\\.)*)"", n => \{ (?<name>\w+) = ", Lines)]
    private static partial Regex Deserializer();

    /// <summary>A property and, on the line before when Kiota names it otherwise, its name in the query.</summary>
    [GeneratedRegex(@"(?:^\s*\[QueryParameter\(""(?<query>[^""]*)""\)\]\s*)?^\s*public (?<type>[^(\r\n]+?) (?<name>\w+)(?: \{ get; set; \}|\s*\{\s*get =>)", Lines)]
    private static partial Regex Accessor();

    [GeneratedRegex(@"^\s*\[EnumMember\(Value = ""(?<wire>(?:[^""\\]|\\.)*)""\)\]\s*(?:#.*\s*)?(?<name>\w+),", Lines)]
    private static partial Regex Value();
}
