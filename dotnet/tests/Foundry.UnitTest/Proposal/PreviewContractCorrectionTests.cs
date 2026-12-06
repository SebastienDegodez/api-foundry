using System.Security.Cryptography;
using System.Text;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.TeamContext;
using static Foundry.UnitTest.ContractCorrection.CorrectedContracts;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What the preview of a contract correction says of where its pull request lands (E1.9, E1.15, E2.4): the contract, its
/// API, its source and file, the repository and branch it would open on, and the digest the pull request must still hold.
/// contract-correction.feature reaches the forge's side of it; here the preview itself, on the doubles of its steps.
/// </summary>
public sealed class PreviewContractCorrectionTests
{
    private const string File = "openapi.yaml";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "payments/order-api");

    [Fact]
    public void ThePreviewOfAGitContractNamesItsApiItsFileAndTheBranchItWouldOpenOn()
    {
        var preview = PreviewOfGitContract("main");

        Assert.Equal(
            ["git:openapi.yaml", "Order API", "1.3", "git", "openapi.yaml", "github", "payments/order-api", "main"],
            [preview.Contract, preview.ApiName, preview.ApiVersion, preview.Source, preview.Path, preview.Target.Forge, preview.Target.Repository, preview.Target.Base]);
    }

    [Fact]
    public void ThePreviewOfAContractWithNoBranchHasNoTarget()
    {
        var sources = new CorrectionSources();
        sources.ImportApi(OrderApi, "Order API-1.3.yaml", WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());

        var preview = Preview(sources, "microcks:Order API-1.3.yaml");

        Assert.Equal(["microcks:Order API-1.3.yaml", "microcks", string.Empty, string.Empty, string.Empty], [preview.Contract, preview.Source, preview.Target.Forge, preview.Target.Repository, preview.Target.Base]);
    }

    [Fact]
    public void TheDigestIsTheHashOfTheTargetTheFileAndTheCorrectedText()
    {
        var preview = PreviewOfGitContract("main");

        Assert.Equal(Sha256Hex("github\npayments/order-api\nmain\n" + File + "\n" + Corrected()), preview.Digest);
    }

    [Fact]
    public void TheDigestOfTheSameCorrectedTextChangesWithTheBranchAndWithItsAbsence()
    {
        var onMain = ContractCorrections.Digest(PreparedOn(RepositoryBranch.Of(Forge.GitHub, OrderRepository.Value, "main")));
        var onRelease = ContractCorrections.Digest(PreparedOn(RepositoryBranch.Of(Forge.GitHub, OrderRepository.Value, "release")));
        var onNone = ContractCorrections.Digest(PreparedOn(null));

        Assert.Equal(Sha256Hex("github\npayments/order-api\nmain\n" + File + "\n" + Corrected()), onMain);
        Assert.Equal(Sha256Hex("github\npayments/order-api\nrelease\n" + File + "\n" + Corrected()), onRelease);
        Assert.Equal(Sha256Hex("\n" + File + "\n" + Corrected()), onNone);
        Assert.Equal(3, new HashSet<string> { onMain, onRelease, onNone }.Count);
    }

    [Fact]
    public void TheDigestOfTheSameCorrectedTextWithNoBranchIsTheHashOfTheFileAndTheText()
    {
        var sources = new CorrectionSources();
        sources.ImportApi(OrderApi, "Order API-1.3.yaml", WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());

        var preview = Preview(sources, "microcks:Order API-1.3.yaml");

        Assert.Equal(Sha256Hex("\n" + preview.Path + "\n" + Corrected()), preview.Digest);
        Assert.NotEqual(PreviewOfGitContract("main").Digest, preview.Digest);
    }

    private static ContractCorrections.PreparedCorrection PreparedOn(RepositoryBranch? branch) =>
        new(
            new ContractCorrectionViewModel("git:" + File, OrderApi, "git", File, branch, WithBothDefects(), Corrected(), []),
            null!,
            new DocumentPath(File),
            new FileRevision(WithBothDefects(), Corrected()),
            new PullRequestText("title", "body"));

    private static ContractCorrectionPreviewViewModel PreviewOfGitContract(string branch)
    {
        var sources = new CorrectionSources();
        sources.SetUp(PaymentsTeam, new TeamSetup(new ContractSource(OrderRepository, new ContractFilePattern(File)), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(PaymentsTeam, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Allow(PaymentsTeam, OrderRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, OrderRepository.Value, branch, File), WithBothDefects(), Outline(0, Adress, false));
        sources.Revise(WithBothDefects(), Corrected());
        return Preview(sources, "git:" + File);
    }

    private static ContractCorrectionPreviewViewModel Preview(CorrectionSources sources, string contract) =>
        new CorrectionWiring(sources).Preview(contract);

    private static string Sha256Hex(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
