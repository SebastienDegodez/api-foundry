using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The runs of a pipeline of Azure DevOps an SDK repository admits, and the repository a text names (EP-007), whose every case the scenarios of
/// sdk-regeneration-azure-devops.feature do not write.
/// </summary>
public sealed class SdkPipelineRunTests
{
    [Theory]
    [InlineData("812734", "refs/heads/main", true)]
    [InlineData("812735", "refs/heads/main", false)]
    [InlineData("812734", "refs/heads/other", false)]
    [InlineData("812734", "refs/pull/1/merge", false)]
    [InlineData("812734", "refs/tags/main", false)]
    [InlineData("812734", "main", false)]
    public void A_run_that_names_its_pipeline_is_admitted_on_the_default_branch_alone(string repository, string reference, bool admitted) =>
        Assert.Equal(admitted, new SdkRepositoryIdentity("812734", new RegenerationBranch("main", "7")).Admits(new PipelineRun(repository, PipelineTrigger.OfPipeline(reference, "7"))));

    // Neither side is ever believed without the other: what Foundry could not read of its forge, or what a token does not name.
    [Theory]
    [InlineData(null, "7", "7", true)]
    [InlineData(null, "9", "7", false)]
    [InlineData(null, "7", null, false)]
    [InlineData(null, null, "7", false)]
    [InlineData(null, null, null, false)]
    [InlineData("schedule", null, "7", false)]
    [InlineData("schedule", "7", null, false)]
    public void A_run_is_admitted_by_the_pipeline_its_forge_names(string? started, string? pipeline, string? regeneration, bool admitted) =>
        Assert.Equal(admitted, new SdkRepositoryIdentity("812734", new RegenerationBranch("main", regeneration))
            .Admits(new PipelineRun("812734", new PipelineTrigger("refs/heads/main", new RunStart(started, pipeline)))));

    [Theory]
    [InlineData("payments/acme-payments-sdk-dotnet", false)]
    [InlineData("contoso/payments/acme-payments-sdk-dotnet", true)]
    public void A_repository_as_a_person_writes_it_tells_its_forge(string text, bool azure)
    {
        var repository = RepositoryName.Written(text);

        Assert.Equal((azure ? Forge.AzureDevOps : Forge.GitHub, text), (repository.Forge, repository.Value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("acme-payments-sdk-dotnet")]
    [InlineData("contoso//acme-payments-sdk-dotnet")]
    [InlineData("a/b/c/d")]
    public void A_text_that_names_no_repository_of_either_forge_is_refused(string text) =>
        Assert.Throws<RepositoryLocationInvalidException>(() => RepositoryName.Written(text));
}
