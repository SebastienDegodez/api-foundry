using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.EventExamples;

/// <summary>Whether the examples of a proposal are of messages: its contract says so, never the names of its operations.</summary>
public sealed class ContractProtocolsTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Theory]
    [InlineData("asyncapi: 3.0.0\ninfo: {title: A, version: '1'}", true)]
    [InlineData("{\"info\": {}, \"asyncapi\": \"2.6.0\"}", true)]
    [InlineData("openapi: 3.2.0\ninfo: {title: A, version: '1', description: 'asyncapi: 3.0.0'}\npaths: {/a: {additionalOperations: {SEND: {responses: {}}}}}", false)]
    [InlineData("openapi: 3.1.0", false)]
    [InlineData("asyncapi: [", false)]
    public async Task The_contract_tells_messages_from_calls(string contract, bool events) =>
        Assert.Equal(events, (await ReviewOfAsync(new SubmittedFile("a.yaml", contract), new ParsedContractProtocols())).Events);

    [Theory]
    [InlineData("# microcksId: films-graph : 1.0.0\ntype Query { a: Int }", ContractProtocol.GraphQl)]
    [InlineData("type Query {", ContractProtocol.Rest)]
    [InlineData("openapi: 3.1.0", ContractProtocol.Rest)]
    [InlineData("asyncapi: 3.0.0", ContractProtocol.Events)]
    public async Task The_contract_tells_its_protocol(string contract, ContractProtocol protocol) =>
        Assert.Equal(protocol, (await ReviewOfAsync(new SubmittedFile("a.graphql", contract), new ParsedContractProtocols())).Protocol);

    [Fact]
    public async Task Without_contract_or_without_reading_it_the_examples_are_of_calls()
    {
        Assert.False((await ReviewOfAsync(null, new ParsedContractProtocols())).Events);
        Assert.False((await ReviewOfAsync(new SubmittedFile("a.yaml", "asyncapi: 3.0.0"), IContractProtocols.CallsOnly)).Events);
    }

    private static async Task<ProposalReviewViewModel> ReviewOfAsync(SubmittedFile? contract, IContractProtocols protocols)
    {
        var proposals = new InMemoryProposalRepository();
        var id = new ProposalId("p");
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(
            new SubmitProposalCommand(id, Payments, "a", "1", "a-1", [], [], [], [], [], contract), TestContext.Current.CancellationToken);
        return await RetrieveProposalUseCase.WithAcceptance(proposals, ITeamAcceptanceRules.Denied, Contributor.OfTheTeam, protocols)
            .HandleAsync(new RetrieveProposalQuery(id, Payments), TestContext.Current.CancellationToken);
    }
}
