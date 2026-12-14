using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The proposed contracts kept in memory: the asynchronous members answer as the synchronous ones, in the team space asked only.</summary>
public sealed class InMemoryProposedContractStoreTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2027-01-06T12:00:00Z", CultureInfo.InvariantCulture);

    private readonly InMemoryProposedContractStore store = new();

    [Fact]
    public async Task TheAsynchronousMembersSaveFindAndListLikeTheSynchronousOnes()
    {
        var token = TestContext.Current.CancellationToken;
        var contract = Proposed("payment-webhooks");

        await store.SaveAsync(contract, token);

        var id = new ProposedContractId(IdOf("payment-webhooks"));
        Assert.True((await store.FindAsync(id, Payments, token))!.IsIdentifiedBy(id, Payments));
        Assert.Null(await store.FindAsync(id, Claims, token));
        Assert.Single(await store.AllInAsync(Payments, token));
        Assert.Empty(await store.AllInAsync(Claims, token));
    }

    private static ProposedContract Proposed(string flow) => ProposedContract.Propose(
        new ProposedContractId(IdOf(flow)),
        Payments,
        new ProposedContractContent(new ProposedFlow(new TrafficFlowName(flow), new ItemName(flow + ".openapi.yaml")),
            new ContractStructure(new ProposedOperations([]), new DocumentText(Document(flow)))),
        Noon);

    private static string Document(string flow) => "openapi: 3.0.3\ninfo: {title: " + flow + ", version: 1.0.0}\n";

    private static string IdOf(string flow) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Document(flow))));
}
