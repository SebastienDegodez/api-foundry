using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Rejections;

namespace Foundry.AotCheck;

/// <summary>The production proposal adapters, natively: the delivery checks (JSON schemas, OpenAPI), the rejection filter, the archive, the file proposal store (source-generated JSON).</summary>
internal static class ProposalAdapterChecks
{
    public static async Task Run(string root)
    {
        var dataset = "tests/Resources/reference/delivery-checks/";
        var examples = new ProposedFile("examples/api-pastry-2.0.examples.yaml", Repository.Read(root, dataset + "valid/api-pastry-2.0.examples.yaml"));
        var contract = new SourceContract("api-pastry-2.0.yaml", Repository.Read(root, dataset + "api-pastry-2.0.yaml"));
        var files = new ProposedFiles([examples]);
        DeliveryCandidate Candidate(ProposedFiles delivered) => new(
            new DeliveryContent(new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")), delivered, new CoverageReport([])), new PullRequestText("title", "")),
            contract);

        var checks = new ParsedDeliveryChecks();
        Assert.That(checks.Check(Candidate(files)).Deliverable(), "the reference examples failed the checks");
        var invalid = new ProposedFiles([new ProposedFile(examples.Path, Repository.Read(root, dataset + "api-examples-v1alpha1/api-pastry-2.0.examples.yaml"))]);
        Assert.That(!checks.Check(Candidate(invalid)).Deliverable(), "an unknown property passed the checks");

        var arazzo = Repository.Read(root, "tests/Resources/reference/arazzo-order-flow/payer-une-commande.arazzo.yaml");
        Assert.That(checks.Check(Candidate(new ProposedFiles([examples, new ProposedFile("arazzo/a.arazzo.yaml", arazzo)]))).Deliverable(), "the reference workflow failed the checks");
        Assert.That(!checks.Check(Candidate(new ProposedFiles([examples, new ProposedFile("arazzo/a.arazzo.yaml", arazzo.Replace("arazzo: 1.1.0", "arazzo: 2.0.0", StringComparison.Ordinal))]))).Deliverable(), "an invalid workflow passed the checks");

        var filtered = new YamlRejectionFilter().WithoutRejected(files, [new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal"))]);
        Assert.That(!filtered.Single().Content.Contains("GET /pastry:", StringComparison.Ordinal) && checks.Check(Candidate(filtered)).Deliverable(), "the rejected example was not removed");

        var archive = await new ZipArchiveWriter().PackAsync(files, CheckToken.Token);
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(archive));
        Assert.That(zip.Entries.Single().FullName == examples.Path, "the archive does not hold the file");

        var directory = Directory.CreateTempSubdirectory("foundry-proposals-").FullName;
        try
        {
            var team = new TeamSpaceId("payments-team");
            var proposal = Foundry.Domain.Proposal.Proposal.Submit(new ProposalId("proposal-1"), team,
                new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")), files, new CoverageReport([])),
                [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))]);
            await new FileProposalStore(directory).SaveAsync(proposal, CheckToken.Token);
            var kept = await new FileProposalStore(directory).FindAsync(new ProposalId("proposal-1"), team, CheckToken.Token);
            Assert.That(kept is not null && kept.PendingCount() == 1, "the file store did not give the proposal back");
            await AutomaticMergeChecks.KeptByAsync(new FileAutomaticMerges(directory), team);
            await OpenedPullRequestChecks.KeptByAsync(new FileOpenedPullRequests(directory), team);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
