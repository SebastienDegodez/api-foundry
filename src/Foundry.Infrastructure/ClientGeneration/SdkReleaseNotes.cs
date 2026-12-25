using System.Globalization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The entry of the changelog a regeneration writes (EP-007): the contract the SDK is generated from, then its changes as the
/// portal words them, those that break a consumer first, each with the migration guide its owner team published, on the page
/// « Changements » of the API at <paramref name="page"/>, or « guide de migration à venir ». In French, as the pull request that
/// carries it. What the contract declares is only ever written in a code span, on one line.
/// </summary>
internal sealed class SdkReleaseNotes(string page)
{
    private const string Added = "added";

    private static readonly MessageBundle Words = MessageBundle.For(Language.French);

    /// <summary>The heading of the entry: the version, or which number to raise when the team manages it.</summary>
    public static string HeadingOf(SdkRelease release) =>
        "## " + (release.Next?.Value ?? Words.Required("sdk.changelog.next." + release.Bump.ToString().ToLower(CultureInfo.InvariantCulture)));

    /// <summary>The lines under the heading; a guide these held lines already link to stays linked, though the portal shows it no more.</summary>
    public IReadOnlyList<string> Of(SdkContract contract, SdkChanges changes, SdkGeneration generation, IReadOnlyList<string> held)
    {
        IEnumerable<string> breaking = changes.IsClassified
            ? changes.Where(change => change.IsBreaking()).Select(change => Guided(change, held))
            : [Words.Required("sdk.changelog.unclassified")];
        var others = changes.Where(change => !change.IsBreaking()).ToLookup(change => change.Change.What.Ruling.Verdict == "risky", change => Told(change.Change));
        return
        [
            Words.Required("sdk.changelog.contract", Escaped.Code(contract.Api.Name.Value), Escaped.Code(contract.Api.Version.Value)),
            .. Section("breaking", breaking),
            .. Section("risky", others[true]),
            .. Section("compatible", others[false]),
            .. Listed(changes.IsClassified && !changes.Any() ? generation.Unclassified().Select(told => Words.Required("sdk.changelog." + told)) : []),
            .. Listed(generation.Kiota is { } kiota ? [Words.Required("sdk.changelog.kiota", Escaped.Code(kiota.Value))] : []),
        ];
    }

    private static IEnumerable<string> Section(string title, IEnumerable<string> told) =>
        told.Any() ? [string.Empty, "### " + Words.Required("sdk.changelog." + title), .. Listed(told)] : [];

    private static IEnumerable<string> Listed(IEnumerable<string> told) => told.Any() ? told.Select(line => "- " + line).Prepend(string.Empty) : [];

    private string Guided(SdkChange change, IReadOnlyList<string> held)
    {
        var told = Told(change.Change);
        var linked = Words.Required("sdk.changelog.guide", told, page);
        return change.Guided || held.Contains("- " + linked) ? linked : Words.Required("sdk.changelog.guideToCome", told);
    }

    private static string Told(ClassifiedChange change)
    {
        var (operation, part) = (Escaped.Code(change.Place.Operation.Name), change.Place.Part);
        var ((kind, value), sign) = (change.What.Fact, change.What.Ruling.Sign);
        if (kind == "operation")
        {
            return Words.Required("sdk.changelog.operation." + (sign == Added ? Added : "removed"), operation);
        }

        var status = Escaped.Code(part.Part);
        var what = Words.Required("ui.compatibility.change." + kind + "." + sign, Escaped.Code(value), Escaped.Code(string.Join('.', part.Location)), status);
        return kind == "response" ? Words.Required("sdk.changelog.operation.changed", operation, what)
            : Words.Required(part.IsInRequest() ? "sdk.changelog.request" : "sdk.changelog.response", operation, what, status);
    }
}

/// <summary>What Kiota wrote, compared with what the repository held (EP-007): whether more than its documentation changed, and the Kiota that wrote it when it is another one.</summary>
internal sealed record SdkGeneration(bool ChangesContract, bool ChangesCode, GeneratorVersion? Kiota)
{
    /// <summary>What to tell of a contract none of whose changes is classified: code that changed all the same (a schema renamed) is never told as documentation.</summary>
    public IEnumerable<string> Unclassified() => this switch
    {
        { ChangesContract: false } when Kiota is not null => [],
        { ChangesCode: true } => ["code"],
        _ => ["documentation"],
    };
}
