using System.Globalization;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the « Changements » page, chosen as the page chooses them (webui <c>changes.ts</c>,
/// <c>shared/kernel/changes.ts</c>) and not yet said in a language (<see cref="Phrase"/>): a version (« v2.4.1 »), a change
/// worded from the verdict of <c>diff.classifier v1</c>, a classification, the state of a comparison, and the review of a
/// guide. Only the hours differ: the page writes the person's time, the Markdown UTC, said so.
/// </summary>
internal static class ChangesContextWords
{
    /// <summary>A property added to a request is worded from its verdict when it is compatible or breaking.</summary>
    private static readonly string[] WordedByVerdict = ["compatible", "breaking"];

    private static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label(key, parameters);

    /// <summary>« v2.4.1 » for a version that starts with a digit, else the version as it is.</summary>
    public static string Version(string version) => version.Length > 0 && char.IsAsciiDigit(version[0]) ? "v" + version : version;

    /// <summary>« v2.4.1 → v3.0.0 ».</summary>
    public static Phrase Versions(VersionComparisonViewModel comparison) =>
        Label("ui.changes.versions", Version(comparison.CurrentVersion), Version(comparison.ProposedVersion));

    /// <summary>« fusionnée le 2026-12-10 à 14:05 UTC » once merged, « proposée par la pull request n°7 de acme/orders-contracts » before.</summary>
    public static Phrase State(VersionComparisonViewModel comparison) => comparison is { State: VersionComparisonViewModel.Merged, MergedAt: { } merged }
        ? Label("ui.changes.merged", Day(merged), Time(merged))
        : Label("ui.changes.proposedBy", comparison.PullRequest.Number.ToString(CultureInfo.InvariantCulture), MarkdownInline.Of(comparison.PullRequest.Repository));

    /// <summary>« comparée le 2026-12-09 à 08:00 UTC ».</summary>
    public static Phrase Compared(VersionComparisonViewModel comparison) => Label("ui.changes.compared", Day(comparison.ComparedAt), Time(comparison.ComparedAt));

    /// <summary>« vérifiée le 2026-12-09 à 08:00 UTC », then « · ancienne » once stale.</summary>
    public static Phrase Verified(DateTimeOffset at, bool stale)
    {
        var verified = Label("ui.changes.verified", Day(at), Time(at));
        return stale ? Phrase.Joined(verified, Label("ui.operations.separator"), Label("ui.changes.stale")) : verified;
    }

    /// <summary>« première version, rien à comparer · importée le 2026-12-01 à 08:00 UTC », or its import date unknown.</summary>
    public static Phrase FirstVersion(DateTimeOffset? importedAt) =>
        Label("ui.changes.firstVersion", importedAt is { } at ? Label("ui.catalogue.imported", Day(at), Time(at)) : Label("ui.catalogue.importedUnknown"));

    /// <summary>
    /// One change as a person reads it: « PENDING retirée de l'énumération status de la réponse », « champ obligatoire reason
    /// ajouté à la requête »; a change of another kind as the compatibility of a correction writes it.
    /// </summary>
    public static Phrase Change(ApiChangeViewModel change)
    {
        var location = change.Location;
        Phrase field = location.Count == 0 ? string.Empty : location[^1];
        var side = change.Part == "request" ? "request" : "response";
        var worded = $"ui.changes.change.{change.Kind}.{side}.{change.Sign}";
        var otherwise = Label($"ui.compatibility.change.{change.Kind}.{change.Sign}", change.Value, string.Join('.', location), change.Part);
        var byWord = Phrase.LabelIfAny(worded, [field, change.Value], otherwise);
        return change.Sign == "added" && WordedByVerdict.Contains(change.Verdict)
            ? Phrase.LabelIfAny($"{worded}.{change.Verdict}", [field, change.Value], byWord)
            : byWord;
    }

    /// <summary>« cassant », « compatible », « risqué pour les clients ».</summary>
    public static Phrase Verdict(ApiChangeViewModel change) => Label("ui.changes.verdict." + change.Verdict);

    /// <summary>« relu par orders-team le 2026-12-08 », then « · ancien » once older than the threshold.</summary>
    public static Phrase Reviewed(ChangeGuideViewModel guide)
    {
        var reviewed = Label("ui.migrationGuides.reviewed", guide.ReviewedBy ?? string.Empty, guide.ReviewedAt is { } at ? Day(at) : string.Empty);
        return guide.Stale ? Phrase.Joined(reviewed, Label("ui.operations.separator"), Label("ui.changes.guide.stale")) : reviewed;
    }

    /// <summary>
    /// « 5 échantillons de trafic · 1 240 appels représentés · le 2026-12-09 », or « pas de trafic observé » for an operation
    /// of no call in the window (FR-302, NFR-02): counts only, the thousands set apart by a narrow space.
    /// </summary>
    public static Phrase Samples(TrafficSamplesViewModel samples) => samples.Calls == 0
        ? Label("ui.changes.samples.none")
        : Phrase.Separated(Label("ui.operations.separator"), [
            Counted("ui.changes.samples", samples.Samples),
            Counted("ui.changes.samples.calls", samples.Calls),
            Label("ui.changes.samples.at", Day(samples.SampledAt)),
        ]);

    private static Phrase Counted(string key, int count) => Label(key + "." + count switch
    {
        0 => "zero",
        1 => "one",
        _ => "many",
    }, count.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u202F'));

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Phrase Time(DateTimeOffset at) => Label("operation.context.utc", at.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture));
}
