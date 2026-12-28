using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rules of the initialisation of an SDK repository (EP-007) the scenarios of sdk-initialisation.feature do not reach one
/// by one: the names of the project, what the manifest says each file is, the branch per language, the state of a repository
/// and the repository that serves a target.
/// </summary>
public sealed class SdkInitialisationRulesTests
{
    private static readonly SdkTarget Payments = new(new ApiName("acme-payments"), ClientLanguage.CSharp);
    private static readonly RepositoryName Dotnet = new(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet");
    private static readonly SdkProject Project = SdkProject.Of(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp));

    [Fact]
    public void The_project_of_an_API_is_named_after_its_client()
    {
        Assert.Equal(("AcmePayments.Client", "AcmePaymentsClient"), (Project.Value, Project.ClassName));
        Assert.Equal(("src/AcmePayments.Client", "src/AcmePayments.Client/Generated", "src/AcmePayments.Client/Custom", "tests/AcmePayments.Client.Tests"),
            (Project.Folder, Project.Generated, Project.Custom, Project.Tests));
    }

    [Theory]
    [InlineData("src/AcmePayments.Client/Generated/AcmePaymentsClient.cs", true)]
    [InlineData("src/AcmePayments.Client/Generated/Models/Refund.cs", true)]
    [InlineData("src/AcmePayments.Client/Generated", false)]
    [InlineData("src/AcmePayments.Client/GeneratedExtras/Refund.cs", false)]
    [InlineData("src/AcmePayments.Client/Custom/README.md", false)]
    [InlineData("tests/src/AcmePayments.Client/Generated/X.cs", false)]
    public void Only_what_lies_under_the_generated_folder_is_generated(string path, bool generated) =>
        Assert.Equal(generated, Project.IsGenerated(path));

    [Fact]
    public void The_manifest_names_the_generated_folder_once_and_the_contract_then_every_other_file_created_once_in_order()
    {
        var files = new SdkFiles([new SdkFile("src/AcmePayments.Client/Generated/AcmePaymentsClient.cs", "a"), new SdkFile("README.md", "b")])
            .And(new SdkFiles([new SdkFile("src/AcmePayments.Client/Generated/Models/Refund.cs", "c"), new SdkFile("contract/acme-payments.yaml", "e"), new SdkFile(".github/workflows/ci.yml", "d")]));
        var manifest = new SdkManifest(new SdkBuild(ApiIdentity.Of("acme-payments", "2.3.0"), GeneratorVersion.Of("1.40.0")), files);

        Assert.Equal(5, files.All.Count);
        Assert.Equal(
        [
            new SdkManifestEntry("src/AcmePayments.Client/Generated/", SdkOwnership.Generated),
            new SdkManifestEntry("contract/acme-payments.yaml", SdkOwnership.Generated),
            new SdkManifestEntry("README.md", SdkOwnership.CreatedOnce),
            new SdkManifestEntry(".github/workflows/ci.yml", SdkOwnership.CreatedOnce),
        ], manifest.Entries(Project));
    }

    [Fact]
    public void The_branch_of_an_initialisation_names_the_stack_of_its_language()
    {
        var initialisation = new SdkInitialisation(new SdkRepository(Payments, Dotnet),
            new SdkManifest(new SdkBuild(ApiIdentity.Of("acme-payments", "2.3.0"), GeneratorVersion.Of("1.40.0")), new SdkFiles([])));

        Assert.Equal(new BranchName("foundry/init-sdk-dotnet"), initialisation.Branch);
        Assert.Equal(Project, initialisation.Project);
        Assert.Equal("dotnet", ClientLanguage.CSharp.Stack);
    }

    [Fact]
    public void A_repository_to_initialise_opens_its_initialisation_an_open_one_does_not_and_an_autonomous_or_unknown_one_refuses_it()
    {
        Assert.True(SdkRepositoryState.ToInitialize.ShouldOpenInitialisation(Dotnet));
        Assert.False(SdkRepositoryState.Initializing(new Uri("https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1")).ShouldOpenInitialisation(Dotnet));

        var refused = Assert.Throws<SdkRepositoryAlreadyInitialisedException>(() => SdkRepositoryState.Autonomous(new ApiVersion("2.3.0")).ShouldOpenInitialisation(Dotnet));
        var unknown = Assert.Throws<SdkRepositoryStateUnknownException>(() => SdkRepositoryState.Unknown.ShouldOpenInitialisation(Dotnet));

        Assert.Equal((Dotnet, new ApiVersion("2.3.0"), "SdkRepositoryAlreadyInitialised"), (refused.Repository, refused.Contract, refused.Message));
        Assert.Equal((Dotnet, "SdkRepositoryStateUnknown"), (unknown.Repository, unknown.Message));
    }

    [Theory]
    [InlineData("acme-payments", "contract/acme-payments.yaml")]
    [InlineData("Acme Payments_v2", "contract/acme-payments-v2.yaml")]
    [InlineData("../../.github/workflows/evil", "contract/github-workflows-evil.yaml")]
    public void The_contract_of_the_repository_is_named_after_the_API_with_letters_digits_and_hyphens_only(string api, string contract) =>
        Assert.Equal(contract, SdkProject.Of(new SdkTarget(new ApiName(api), ClientLanguage.CSharp)).Contract);

    [Fact]
    public void The_repository_that_serves_a_target_is_the_one_given_for_its_API_and_language()
    {
        var orders = new SdkRepository(new SdkTarget(new ApiName("acme-orders"), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, "orders-team/acme-orders-sdk"));
        var given = new SdkRepositories([orders, new SdkRepository(Payments, Dotnet)]);

        Assert.Equal(new SdkRepository(Payments, Dotnet), given.Serving(Payments));
        Assert.Null(SdkRepositories.None.Serving(Payments));
    }
}
