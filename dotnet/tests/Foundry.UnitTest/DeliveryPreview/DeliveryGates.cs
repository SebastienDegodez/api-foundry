using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeliveryPreview;

/// <summary>
/// The delivery gate of the core tests: the pull request is worded as the message files of the entry point word it (French
/// and English), and its review links point to <see cref="ReviewPageOfTheTests"/>. Port of DeliveryGates.java.
/// </summary>
internal static class DeliveryGates
{
    public static readonly ReviewPage ReviewPageOfTheTests = new(new Uri("https://foundry.test/review"));

    public static readonly IRejectionFilter KeepFiles = new KeepingFilter();

    /// <summary>A gate where every team space writes its pull requests in that language.</summary>
    public static DeliveryGate Gate(IRejectionFilter filter, Language language, IDeliveryChecks checks) =>
        new(filter, Descriptions(new SameLanguage(language)), checks);

    public static DeliveryGate Gate(IRejectionFilter filter, IDeliveryChecks checks) => Gate(filter, Language.English, checks);

    public static PullRequestDescriptions Descriptions(IPullRequestLanguagesGateway languages) =>
        new(languages, new BundleWording(), ReviewPageOfTheTests);

    private sealed class KeepingFilter : IRejectionFilter
    {
        public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) => files;
    }

    private sealed class SameLanguage(Language language) : IPullRequestLanguagesGateway
    {
        public Language Of(TeamSpaceId teamSpaceId) => language;
    }

    /// <summary>The words of the message files, in French and English.</summary>
    private sealed class BundleWording : IPullRequestWording
    {
        public string Title(Language language, string api) => French(language) ? "Exemples pour " + api : "Examples for " + api;

        public string Summary(Language language, int examples, string api) =>
            French(language) ? examples + " exemples pour " + api + "." : examples + " examples for " + api + ".";

        public string FilesHeading(Language language) => French(language) ? "Fichiers" : "Files";

        public string GroupHeading(Language language, Severity severity, int changes) =>
            severity == Severity.Breaking ? (French(language) ? "Cassant (" : "Breaking (") + changes + ")" : "Compatible (" + changes + ")";

        public string Truncated(Language language) => French(language)
            ? "Coupé pour tenir dans GitHub : la page de revue montre chaque changement."
            : "Cut to fit GitHub: the review page shows every change.";

        private static bool French(Language language) => language == Language.French;
    }
}
