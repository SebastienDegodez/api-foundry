using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>
/// The names of a repository and of a branch (E1.1, E1.5): segments of git names every forge reads alike, anything else
/// refused before a forge is asked. Port of RepositoryBranchTest.java.
/// </summary>
public sealed class RepositoryBranchTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("order-api")]
    [InlineData("payments/")]
    [InlineData("/order-api")]
    [InlineData("payments//order-api")]
    [InlineData("payments/../order-api")]
    [InlineData("payments/.hidden")]
    [InlineData("payments/order-api.")]
    [InlineData("payments/order..api")]
    [InlineData("payments/order-api.lock")]
    [InlineData("acme/payments/order-api")]
    [InlineData("payments/order api")]
    [InlineData("payments\\order-api")]
    [InlineData("https://github.com/payments/order-api")]
    public void RefusesWhatNamesNoRepositoryNamingTheText(string? text)
    {
        var refusal = Assert.Throws<RepositoryLocationInvalidException>(() => new RepositoryName(Forge.GitHub, text!));
        Assert.Equal(text ?? "null", refusal.Text);
        Assert.Equal("RepositoryLocationInvalid", refusal.Message);
    }

    [Theory]
    [InlineData("Payments/order-api")]
    [InlineData("contoso/Payments/order-api/extra")]
    [InlineData("contoso//order-api")]
    [InlineData("contoso/Pay ments/order-api")]
    [InlineData("contoso/../order-api")]
    public void RefusesAnAzureDevOpsNameThatIsNotThreeSegments(string text) =>
        Assert.Equal(text, Assert.Throws<RepositoryLocationInvalidException>(() => new RepositoryName(Forge.AzureDevOps, text)).Text);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("release/")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("main.lock")]
    [InlineData("feature~1")]
    [InlineData("main:x")]
    [InlineData("a b")]
    public void RefusesWhatNamesNoBranch(string? text) =>
        Assert.Throws<RepositoryLocationInvalidException>(() => new BranchName(text!));

    [Fact]
    public void NamesAForgeAsATeamNamesIt()
    {
        Assert.Same(Forge.GitHub, Forge.Named("github"));
        Assert.Equal("github", Forge.GitHub.Identifier);
        Assert.Equal("GitHub", Forge.GitHub.DisplayName);
        Assert.Same(Forge.AzureDevOps, Forge.Named("azure-devops"));
        Assert.Equal("azure-devops", Forge.AzureDevOps.Identifier);
        Assert.Equal("Azure DevOps", Forge.AzureDevOps.DisplayName);
        Assert.Equal("gitlab", Assert.Throws<RepositoryLocationInvalidException>(() => Forge.Named("gitlab")).Text);
        Assert.Equal("null", Assert.Throws<RepositoryLocationInvalidException>(() => Forge.Named(null)).Text);
    }

    [Fact]
    public void KeepsAGitHubNameInLowerCaseAndAnAzureDevOpsNameAsWritten()
    {
        Assert.Equal("payments/order-api", new RepositoryName(Forge.GitHub, "Payments/Order-API").Value);
        Assert.Equal("Contoso/Payments/Order-API", new RepositoryName(Forge.AzureDevOps, "Contoso/Payments/Order-API").Value);
        Assert.Equal("main", RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main").Branch.Value);
    }

    [Fact]
    public void ACreatedPrefixNeedsFewerSegmentsThanARepository()
    {
        Forge.AzureDevOps.RequirePrefix("contoso/payments");
        Assert.Throws<RepositoryLocationInvalidException>(() => Forge.GitHub.RequirePrefix("payments/order-api"));
    }
}
