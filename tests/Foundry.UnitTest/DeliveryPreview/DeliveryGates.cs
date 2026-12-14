using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.DeliveryPreview;

/// <summary>
/// The delivery sources of the core tests: the rejection filter and the checks the gate runs, and the pull request writer
/// of each team space, worded as the message files of the entry point word it (French and English). Its review links
/// point to <see cref="ReviewPageOfTheTests"/>.
/// </summary>
internal static class DeliveryGates
{
    public static readonly ReviewPage ReviewPageOfTheTests = new(new Uri("https://foundry.test/review"));

    public static readonly IRejectionFilter KeepFiles = new KeepingFilter();

    /// <summary>Sources where every team space writes its pull requests in that language.</summary>
    public static IDeliverySources Sources(IRejectionFilter filter, Language language, IDeliveryChecks checks) =>
        Sources(filter, new SameLanguage(language), checks);

    public static IDeliverySources Sources(IRejectionFilter filter, IDeliveryChecks checks) => Sources(filter, Language.English, checks);

    public static IDeliverySources Sources(IRejectionFilter filter, IPullRequestLanguagesGateway languages, IDeliveryChecks checks) =>
        new TestSources(filter, checks, languages, new BundleWording(), ReviewPageOfTheTests);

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
            ValueTask.FromResult(Of(teamSpaceId));

        public Language Of(TeamSpaceId teamSpaceId) => language;
    }

    /// <summary>The test's own sources: they own no rule, they hand the production texts the ports they are given.</summary>
    private sealed class TestSources(IRejectionFilter filter, IDeliveryChecks checks, IPullRequestLanguagesGateway languages,
        IPullRequestWording wording, ReviewPage reviewPage) : IDeliverySources
    {
        private readonly PullRequestMarkdown markdown = new(wording, reviewPage);

        public IRejectionFilter Filter => filter;

        public IDeliveryChecks Checks => checks;

        public IPullRequestWriter Writer(TeamSpaceId teamSpace) => new Writing(languages, teamSpace, markdown);

        public PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace) =>
            PullRequestTexts.Describe(proposal, languages.Of, teamSpace, markdown);

        private sealed class Writing(IPullRequestLanguagesGateway languages, TeamSpaceId teamSpace, PullRequestMarkdown markdown) : IPullRequestWriter
        {
            public PullRequestText Write(DomainProposal proposal) =>
                PullRequestTexts.Generated(proposal, languages.Of, teamSpace, markdown);
        }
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
