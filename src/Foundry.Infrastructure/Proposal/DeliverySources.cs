using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// Proposal's <see cref="IDeliverySources"/>: reads the team space's language and wording, then hands the writer to the
/// domain's <see cref="DeliveryGate"/>, which decides. Owns no rule: it only wires the ports to the pure statics of
/// <see cref="PullRequestDescribing"/> and to the gate.
/// </summary>
public sealed class DeliverySources(DeliveryGate gate, IPullRequestLanguagesGateway languages, IPullRequestWording wording,
    ReviewPage reviewPage) : IDeliverySources
{
    public PullRequestDescription Describe(DomainProposal proposal, TeamSpaceId teamSpace) =>
        PullRequestDescribing.Describe(languages, wording, reviewPage, proposal, teamSpace);

    public DeliveryCandidate Candidate(DomainProposal proposal, TeamSpaceId teamSpace) =>
        gate.Candidate(proposal, Writer(teamSpace));

    public CheckReport Check(DomainProposal proposal, TeamSpaceId teamSpace) =>
        gate.Check(proposal, Writer(teamSpace));

    public DeliveryContent Export(DomainProposal proposal, TeamSpaceId teamSpace) =>
        gate.Export(proposal, Writer(teamSpace));

    public IPullRequestWriter Writer(TeamSpaceId teamSpace) => new GeneratedText(languages, wording, reviewPage, teamSpace);

    /// <summary>Writes the text Foundry generates, in the team space's language, when the gate asks for it (lazily, as before).</summary>
    private sealed class GeneratedText(IPullRequestLanguagesGateway languages, IPullRequestWording wording, ReviewPage reviewPage,
        TeamSpaceId teamSpace) : IPullRequestWriter
    {
        public PullRequestText Write(DomainProposal proposal) =>
            PullRequestDescribing.Write(languages, wording, reviewPage, teamSpace, proposal);
    }
}
