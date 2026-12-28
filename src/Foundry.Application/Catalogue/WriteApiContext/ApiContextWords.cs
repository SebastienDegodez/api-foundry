using Foundry.Domain.Catalogue;
using System.Globalization;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the card of an API in the catalogue, chosen as the page of the API chooses them (webui <c>apiFacts.ts</c>) and not yet
/// said in a language (<see cref="Phrase"/>): its protocol, its contract / traffic divergences and its audit for a REST API,
/// its examples reviewed and delivered or verified, the review of its proposed contract, and when Microcks imported it, each
/// with its date. Only the hours differ: the card writes the person's time, the context UTC, said so; and the divergences,
/// which the card dates by their age, are dated by their day and hour too.
/// </summary>
internal static class ApiContextWords
{
    /// <summary>Only a REST API has the OpenAPI contract the audit and the traffic counts read (EP-001-S16).</summary>
    private const string OpenApi = "REST";

    /// <summary>An Events API counts its examples as messages (EP-001-S13).</summary>
    private const string Events = "EVENT";

    private static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label(key, parameters);

    /// <summary>« Protocole : REST ».</summary>
    public static Phrase Protocol(CatalogueApiViewModel card) =>
        Label("operation.context.line", Label("ui.catalogue.protocol"), Label("ui.catalogue.protocol." + card.Protocol));

    /// <summary>The dated facts of the card, in its order: divergences, examples, audit, then the import or the proposed contract.</summary>
    public static IReadOnlyList<Phrase> Facts(CatalogueApiViewModel card)
    {
        var openApi = card.Protocol == OpenApi;
        return
        [
            .. openApi ? [Divergences(card.Divergences)] : (Phrase[])[],
            Examples(card.Examples, card.Protocol),
            .. openApi ? [Audit(card.Audit)] : (Phrase[])[],
            .. card.Proposal is { } proposal
                ? (Phrase[])[Label("ui.catalogue.withoutContract"), Label("ui.catalogue.proposal." + ProposalState(proposal.State), Day(proposal.At))]
                : [Imported(card.ImportedAt)],
        ];
    }

    /// <summary>
    /// « 0 écart contrat / trafic · vérifié il y a 40 min · le 2026-12-09 10:20 UTC », « 1 écart cassant · 3 non cassants, dont
    /// 1 accepté · … », or « pas de trafic observé », never « 0 écart », when no traffic was observed (EP-001-S10).
    /// </summary>
    private static Phrase Divergences(CatalogueDivergencesViewModel divergences)
    {
        if (divergences is not { Breaking: { } breaking, NonBreaking: { } nonBreaking, CheckedAt: { } checkedAt, Age: { } age })
        {
            return Label("ui.catalogue.divergences.notObserved");
        }

        var counts = breaking + nonBreaking == 0
            ? Label("ui.catalogue.divergences.none")
            : Label("ui.catalogue.divergences.counts", Counted("ui.catalogue.divergences.breaking", breaking), Counted("ui.catalogue.divergences.nonBreaking", nonBreaking));
        var accepted = divergences.Accepted ?? 0;
        var found = accepted > 0 ? Counted("ui.catalogue.divergences.accepted", accepted, counts) : counts;
        var checkedAgo = Label("ui.catalogue.divergences.checked", found, Label("ui.catalogue.verified", OperationContextWords.AgeText(age)));
        return Label("api.context.on", checkedAgo, Utc(checkedAt));
    }

    /// <summary>
    /// « 48 exemples vérifiés dans Microcks au 2026-12-08 » once some are verified, else « 61 exemples relus et livrés au
    /// 2026-12-08 », or « aucun exemple relu et livré »; never those the team's rule accepted (EP-001-S07, EP-001-S13).
    /// </summary>
    private static Phrase Examples(CatalogueExamplesViewModel examples, string protocol)
    {
        if (examples.Verified > 0)
        {
            var verified = Counted(protocol == Events ? "ui.catalogue.examples.verifiedMessages" : "ui.catalogue.examples.verified", examples.Verified);
            return examples.VerifiedAt is { } replayed ? Label("ui.catalogue.examples.dated", verified, Day(replayed)) : verified;
        }

        var reviewed = Counted("ui.catalogue.examples", examples.Reviewed);
        return examples is { Reviewed: > 0, DeliveredAt: { } delivered } ? Label("ui.catalogue.examples.dated", reviewed, Day(delivered)) : reviewed;
    }

    /// <summary>
    /// « audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20 UTC », then « · dernier audit en échec le … »
    /// after a failure; « audit en échec le … » when no audit succeeded; « pas encore audité » otherwise. Never its detail.
    /// </summary>
    private static Phrase Audit(CatalogueAuditViewModel audit)
    {
        Phrase? summary = audit.AuditedAt is { } auditedAt
            ? Label("ui.catalogue.audit.summary", Counted("ui.catalogue.audit.errors", audit.Errors ?? 0), Counted("ui.catalogue.audit.warnings", audit.Warnings ?? 0),
                Day(auditedAt), Hour(auditedAt))
            : null;
        return (summary, audit.FailedAt) switch
        {
            ({ } succeeded, { } failedAt) => Label("ui.catalogue.audit.lastFailed", succeeded, Day(failedAt), Hour(failedAt)),
            ({ } succeeded, null) => succeeded,
            (null, { } failedAt) => Label("ui.catalogue.audit.failed", Day(failedAt), Hour(failedAt)),
            _ => Label("ui.catalogue.audit.notYet"),
        };
    }

    /// <summary>« importée le 2026-12-01 à 09:00 UTC », or « date d'import inconnue ».</summary>
    internal static Phrase Imported(DateTimeOffset? importedAt) =>
        importedAt is { } at ? Label("ui.catalogue.imported", Day(at), Hour(at)) : Label("ui.catalogue.importedUnknown");

    /// <summary>A count as the message files write it: zero, one or many, after the parameters before it.</summary>
    private static Phrase Counted(string key, int count, params Phrase[] before)
    {
        var form = count switch
        {
            0 => "zero",
            1 => "one",
            _ => "many",
        };
        return Label(key + "." + form, [.. before, count.ToString(CultureInfo.InvariantCulture)]);
    }

    private static string ProposalState(ProposalReviewState state) => state switch
    {
        ProposalReviewState.Accepted => "accepted",
        ProposalReviewState.Rejected => "rejected",
        _ => "inReview",
    };

    private static Phrase Utc(DateTimeOffset at) => Label("operation.context.utc", at.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

    private static Phrase Hour(DateTimeOffset at) => Label("operation.context.utc", at.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture));

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
