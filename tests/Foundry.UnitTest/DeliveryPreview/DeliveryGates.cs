using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.DeliveryPreview;

/// <summary>
/// The delivery gate of the core tests: the domain's <see cref="DeliveryGate"/>, and the sources that give it the pull
/// request writer. The pull request is worded as the message files of the entry point word it (French and English), and
/// its review links point to <see cref="ReviewPageOfTheTests"/>.
/// </summary>
internal static class DeliveryGates
{
    public static readonly ReviewPage ReviewPageOfTheTests = new(new Uri("https://foundry.test/review"));

    public static readonly IRejectionFilter KeepFiles = new KeepingFilter();

    public static DeliveryGate Gate(IRejectionFilter filter, IDeliveryChecks checks) => new(filter, checks);

    /// <summary>Sources where every team space writes its pull requests in that language.</summary>
    public static IDeliverySources Sources(IRejectionFilter filter, Language language, IDeliveryChecks checks) =>
        Sources(filter, new SameLanguage(language), checks);

    public static IDeliverySources Sources(IRejectionFilter filter, IDeliveryChecks checks) => Sources(filter, Language.English, checks);

    public static IDeliverySources Sources(IRejectionFilter filter, IPullRequestLanguagesGateway languages, IDeliveryChecks checks) =>
        new TestSources(Gate(filter, checks), languages, new BundleWording(), ReviewPageOfTheTests);

    /// <summary>Sources that describe pull requests in the languages given, for the description use cases.</summary>
    public static IDeliverySources Sources(IPullRequestLanguagesGateway languages) =>
        Sources(KeepFiles, languages, new ScriptedDeliveryChecks());

    private sealed class KeepingFilter : IRejectionFilter
    {
        public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) => files;
    }

    private sealed class SameLanguage(Language language) : IPullRequestLanguagesGateway
    {
        public Language Of(TeamSpaceId teamSpaceId) => language;
    }

    /// <summary>The test's own forwarding of <see cref="IDeliverySources"/>: it owns no rule, it calls the pure statics and the gate.</summary>
    private sealed class TestSources(DeliveryGate gate, IPullRequestLanguagesGateway languages, IPullRequestWording wording,
        ReviewPage reviewPage) : IDeliverySources
    {
        public PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace) =>
            PullRequestDescribing.Describe(languages, wording, reviewPage, proposal, teamSpace);

        public DeliveryCandidate Candidate(DomainProposal proposal, TeamSpaceId teamSpace) => gate.Candidate(proposal, Writer(teamSpace));

        public CheckReport Check(DomainProposal proposal, TeamSpaceId teamSpace) => gate.Check(proposal, Writer(teamSpace));

        public DeliveryContent Export(DomainProposal proposal, TeamSpaceId teamSpace) => gate.Export(proposal, Writer(teamSpace));

        public IPullRequestWriter Writer(TeamSpaceId teamSpace) => new GeneratedText(languages, wording, reviewPage, teamSpace);

        private sealed class GeneratedText(IPullRequestLanguagesGateway languages, IPullRequestWording wording, ReviewPage reviewPage,
            TeamSpaceId teamSpace) : IPullRequestWriter
        {
            public PullRequestText Write(DomainProposal proposal) =>
                PullRequestDescribing.Write(languages, wording, reviewPage, teamSpace, proposal);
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
