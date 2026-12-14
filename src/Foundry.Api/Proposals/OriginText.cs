using Foundry.Infrastructure.Messages;

namespace Foundry.Api.Proposals;

/// <summary>
/// The kind of a value's origin as the review's chips name it, and that origin in the person's language: the first kind
/// whose prefix the origin starts with (<c>dictionary pastries</c> is <c>dictionary</c>), a generator's otherwise.
/// </summary>
internal static class OriginText
{
    /// <summary>The kinds in the order they are tried, each with its prefix (a method, not a field read once).</summary>
    private static (string Kind, string Prefix)[] Kinds() =>
    [
        ("contract", "contract"),
        ("dispatch", "dispatch key"),
        ("dictionary", "dictionary "),
        ("memory", "memory "),
        ("gherkin", "gherkin "),
        ("technique", "technique "),
        ("arazzo", "arazzo "),
        ("reviewer", "reviewer"),
        ("expression", "microcks expression"),
        ("ai", "ai "),
        ("masked", "traffic masked"),
        ("traffic", "traffic"),
    ];

    public static string Kind(string origin) => KindOf(origin)?.Kind ?? "generator";

    public static string Of(string origin, MessageBundle messages) => KindOf(origin) is var (kind, prefix)
        ? messages.Text("origin." + kind, origin[prefix.Length..])
        : messages.Text("origin.generator", origin);

    private static (string Kind, string Prefix)? KindOf(string origin) =>
        Kinds().Where(kind => origin.StartsWith(kind.Prefix, StringComparison.Ordinal)).Select(kind => ((string, string)?)kind).FirstOrDefault();
}
