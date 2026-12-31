using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The contract in force of an API as a file: its text, unchanged, and its name, that of the API and its version in the format
/// the text is written in (<c>acme-payments-2.3.0.yaml</c>). The name comes from the contract: any character but a letter, a digit, a
/// dot, a dash or an underscore of ASCII is written as a dash, so that it names a file and nothing else.
/// </summary>
public sealed record DownloadedContract
{
    private const string Unnamed = "contract";
    private const string GraphQlFormat = ".graphql";

    private DownloadedContract(string name, string text)
    {
        Name = name;
        Text = text;
    }

    public string Name { get; }

    public string Text { get; }

    /// <summary>Whether the text is written in JSON; in YAML otherwise.</summary>
    public bool Json => !GraphQl && IsJson(Text);

    /// <summary>Whether the text is a GraphQL schema.</summary>
    public bool GraphQl => Name.EndsWith(GraphQlFormat, StringComparison.Ordinal);

    public static DownloadedContract Of(ApiIdentity api, string text) => Written(api, text, IsJson(text) ? ".json" : ".yaml");

    /// <summary>The schema of a GraphQL API as a file (<c>films-graph-1.0.0.graphql</c>).</summary>
    public static DownloadedContract OfGraphQl(ApiIdentity api, string text) => Written(api, text, GraphQlFormat);

    private static DownloadedContract Written(ApiIdentity api, string text, string format)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(text);
        return new(Cleaned(api.Name.Value + "-" + api.Version.Value) + format, text);
    }

    private static bool IsJson(string text) => text.AsSpan().TrimStart("\uFEFF \t\r\n").StartsWith('{');

    private static string Cleaned(string name)
    {
        var words = string.Concat(name.Select(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' ? character : '-'))
            .Split('-', StringSplitOptions.RemoveEmptyEntries);
        var cleaned = string.Join('-', words).Trim('.', '-');
        return cleaned.Length > 0 ? cleaned : Unnamed;
    }
}
