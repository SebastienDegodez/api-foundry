using System.Globalization;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the pages of the « Portail partenaires » (FR-607, FR-104), chosen as the page chooses them (webui
/// <c>partners.ts</c>) and not yet said in a language (<see cref="Phrase"/>): « version 2.3.0 », « vérifiée le 2027-01-06 »,
/// and a verified example: its name, « nominal » or « erreur 422 », « technique : valeurs limites » and « relu par l'équipe
/// propriétaire le 2027-01-05 », never who reviewed it.
/// </summary>
internal static class PartnerContextWords
{
    /// <summary>« version 2.3.0 ».</summary>
    public static Phrase Version(string version) => Phrase.Label("ui.partnerPortal.version", version);

    /// <summary>« vérifiée le 2027-01-06 »: the day of the pass that verified the API.</summary>
    public static Phrase Verified(DateTimeOffset at) => Phrase.Label("ui.partnerPortal.verified", Day(at));

    /// <summary>A verified example as the page writes it, the review attributed to the owner team.</summary>
    public static IReadOnlyList<Phrase> Example(PartnerExampleViewModel example) =>
    [
        example.Example,
        KindText(example),
        Phrase.Label("ui.operations.examples.technique", Phrase.LabelOr("ui.partnerPortal.technique." + example.Technique, example.Technique)),
        example.ReviewedAt is { } at
            ? Phrase.Label("ui.partnerPortal.example.reviewed", Day(at))
            : Phrase.Label("ui.partnerPortal.example.reviewedUndated"),
    ];

    /// <summary>« nominal », « erreur 422 », or « erreur » when Foundry knows no status.</summary>
    private static Phrase KindText(PartnerExampleViewModel example)
    {
        if (example.Kind == "nominal")
        {
            return Phrase.Label("ui.operations.examples.nominal");
        }

        return example.Status is { } status ? Phrase.Label("ui.operations.examples.error", status) : Phrase.Label("ui.operations.examples.errorUnknown");
    }

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
