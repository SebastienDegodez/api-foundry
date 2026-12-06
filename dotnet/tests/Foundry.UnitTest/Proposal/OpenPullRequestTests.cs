using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What pull-request-from-review.feature does not reach (E4.3): a pull request the forge pinned is handed to the team's
/// rule of automatic merge, whose failure is logged as a printable line while the opening stands.
/// </summary>
public sealed class OpenPullRequestTests
{
    private static readonly TeamSpaceId ClaimsQa = new("claims-qa-team");
    private static readonly ProposalId Claims = new("claims-api-0.9");
    private static readonly RepositoryName ClaimsApi = new(Forge.GitHub, "claims/claims-api");
    private static readonly ReviewItemKey Example = new(new OperationKey("POST /claims"), new ItemName("claim 1"));

    [Fact]
    public void APinnedPullRequestGoesToTheRuleOfAutomaticMergeWhoseFailureIsLoggedPrintable()
    {
        InMemoryProposalRepository proposals = new();
        InMemoryDecisionJournal journal = new();
        FixedDecisionClock clock = new();
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Claims.Value, ClaimsQa, "Claims API", "0.9", Claims.Value,
            [new SubmittedFile("examples/claims-api-0.9.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]));
        new AcceptItemUseCase(proposals, proposals, journal, clock).Handle(new AcceptItemCommand(Claims, ClaimsQa, Example, new Reviewer("Lina")));
        List<ScheduleAutomaticMergeCommand> scheduled = [];
        RecordedWarnings log = new();
        OpenPullRequestUseCase openPullRequest = new(proposals, proposals, DeliveryGates.Gate(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()),
            new PinningForge(), AdminBindings.DeclaredAndBound(new Declared()), new IdentifyRepositoryOwnerUseCase(new NoBindings()),
            command =>
            {
                scheduled.Add(command);
                throw new InvalidOperationException("rule\nforged line");
            },
            new PullRequestTrace(journal, clock), log);

        var opened = openPullRequest.Handle(new OpenPullRequestCommand(Claims, ClaimsQa, RepositoryBranch.Of(Forge.GitHub, ClaimsApi.Value, "main"),
            new Reviewer("Lina")));

        Assert.Equal(new Uri("https://github.com/claims/claims-api/pull/7"), opened.Address);
        Assert.Equal(new PullRequestPin("7", new MergeCommit("abc123")), Assert.Single(scheduled).PullRequest.Pin());
        Assert.Equal(["The pull request of proposal claims-api-0.9 opened; the team's rule of automatic merge could not take it: rule\\u000aforged line"],
            log.Messages);
    }

    public static TheoryData<string?, string> Texts => new()
    {
        { "plain", "plain" },
        { "a" + (char)0x0D + (char)0x0A + "b" + (char)0x09 + "c", "a\\u000d\\u000ab\\u0009c" },
        { "x" + (char)0x2028 + "y" + (char)0x2029 + "z" + (char)0x85, "x\\u2028y\\u2029z\\u0085" },
        { null, "null" },
    };

    [Theory]
    [MemberData(nameof(Texts))]
    public void APrintableTextEscapesEveryControlCharacter(string? text, string printable) => Assert.Equal(printable, Printable.Of(text));

    private sealed class PinningForge : IPullRequestForgeGateway
    {
        public OpenedPullRequest Open(Foundry.Domain.Proposal.PullRequestDelivery delivery) =>
            new(new Uri("https://github.com/" + delivery.Base().Repository.Value + "/pull/7"), delivery.Branch(),
                new PullRequestPin("7", new MergeCommit("abc123")));
    }

    private sealed class Declared : ITeamRepositoriesGateway
    {
        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new([ClaimsApi]);
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public RepositoryOwners Owners() => RepositoryOwners.None();
    }

    private sealed class RecordedWarnings : IPullRequestLog
    {
        public List<string> Messages { get; } = [];

        public void AutomaticMergeNotTaken(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.AutomaticMergeNotTaken(proposalId, failure));

        public void JournalNotKept(string proposalId, string? failure) =>
            Messages.Add(PullRequestLogTexts.JournalNotKept(proposalId, failure));
    }
}
