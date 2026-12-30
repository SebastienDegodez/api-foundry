using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.DeliveryPreview;

/// <summary>
/// The delivery sources of the core tests: the rejection filter and the checks the gate runs, and the pull request writer
/// of each team space (the production <see cref="DeliverySources"/>), worded as the message files of the entry point word
/// it (French and English). Its review links point to <see cref="ReviewPageOfTheTests"/>.
/// </summary>
internal static class DeliveryGates
{
    public static readonly ReviewPage ReviewPageOfTheTests = new(new Uri("https://foundry.test/review"));

    public static readonly IRejectionFilter KeepFiles = new KeepingFilter();

    /// <summary>Sources where every team space writes its pull requests in that language.</summary>
    public static IDeliverySources Sources(IRejectionFilter filter, Language language, IAsyncDeliveryChecks checks) =>
        Sources(filter, new SameLanguage(language), checks);

    public static IDeliverySources Sources(IRejectionFilter filter, IAsyncDeliveryChecks checks) => Sources(filter, Language.English, checks);

    public static IDeliverySources Sources(IRejectionFilter filter, IPullRequestLanguagesGateway languages, IAsyncDeliveryChecks checks) =>
        new DeliverySources(filter, checks, languages, new BundleWording(), ReviewPageOfTheTests);

    /// <summary>Sources that describe pull requests in the languages given, for the description use cases.</summary>
    public static IDeliverySources Sources(IPullRequestLanguagesGateway languages) =>
        Sources(KeepFiles, languages, new ScriptedDeliveryChecks());

    private sealed class KeepingFilter : IRejectionFilter
    {
        public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) => files;
    }

    private sealed class SameLanguage(Language language) : IPullRequestLanguagesGateway
    {
        public ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(language);
    }

    /// <summary>The words of the message files, in French and English.</summary>
    private sealed class BundleWording : IPullRequestWording
    {
        public string Title(Language language, string api) => French(language) ? "Exemples pour " + api : "Examples for " + api;

        public string Summary(Language language, int examples, string api) =>
            French(language) ? examples + " exemples pour " + api + "." : examples + " examples for " + api + ".";

        public string FilesHeading(Language language) => French(language) ? "Fichiers" : "Files";

        public string Replacing(Language language) => French(language)
            ? "remplace le fichier du même nom que le dépôt aurait déjà"
            : "replaces the file of the same name the repository may already hold";

        public string GroupHeading(Language language, Severity severity, int changes) =>
            severity == Severity.Breaking ? (French(language) ? "Cassant (" : "Breaking (") + changes + ")" : "Compatible (" + changes + ")";

        public string Truncated(Language language) => French(language)
            ? "Coupé pour tenir dans GitHub : la page de revue montre chaque changement."
            : "Cut to fit GitHub: the review page shows every change.";

        private static bool French(Language language) => language == Language.French;
    }
}
