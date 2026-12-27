using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>
/// The repository a Microcks importer reads, told from its URL (API ownership rule): the forms GitHub gives a file, on
/// github.com and on a GitHub Enterprise Server; the forms Azure DevOps gives a file, on dev.azure.com, on the legacy
/// {organization}.visualstudio.com and on an Azure DevOps Server; any other URL (GitLab, a plain HTTP server) names no
/// repository (common API).
/// </summary>
public sealed class ImporterRepositoriesTests
{
    private static readonly Uri DevAzure = new("https://dev.azure.com");
    private static readonly ImporterRepositories GitHubCom = new(new Uri("https://api.github.com"), DevAzure);
    private static readonly ImporterRepositories Enterprise = new(new Uri("https://github.example/api/v3"), DevAzure);
    private static readonly ImporterRepositories AzureDevOpsServer = new(new Uri("https://api.github.com"), new Uri("https://tfs.example.com/tfs"));

    [Theory]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/main/openapi.yaml", "payments/order-api")]
    [InlineData("https://github.com/payments/order-api/raw/main/contracts/openapi.yaml", "payments/order-api")]
    [InlineData("https://github.com/payments/order-api/blob/main/openapi.yaml?raw=true", "payments/order-api")]
    [InlineData("https://GitHub.com/payments/order-api.git", "payments/order-api")]
    [InlineData("https://www.github.com/Payments/Order-API/raw/main/openapi.yaml", "payments/order-api")]
    [InlineData("https://api.github.com:443/repos/payments/order-api/contents/openapi.yaml", "payments/order-api")]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/openapi.yaml?ref=main", "payments/order-api")]
    public void Reads_the_repository_of_a_GitHub_file(string url, string repository) =>
        Assert.Equal(new RepositoryName(Forge.GitHub, repository), GitHubCom.Of(url));

    [Theory]
    [InlineData("https://github.example/payments/order-api/raw/main/openapi.yaml", "payments/order-api")]
    [InlineData("https://github.example/raw/payments/order-api/main/openapi.yaml", "payments/order-api")]
    [InlineData("https://github.example/api/v3/repos/payments/order-api/contents/openapi.yaml", "payments/order-api")]
    [InlineData("https://GITHUB.example:443/api/v3/repos/payments/order-api/contents/openapi.yaml", "payments/order-api")]
    public void Reads_the_repository_of_a_GitHub_Enterprise_Server_file(string url, string repository) =>
        Assert.Equal(new RepositoryName(Forge.GitHub, repository), Enterprise.Of(url));

    // EP-007: the file whose commits an SDK follows, and the branch the URL names.
    [Theory]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/main/openapi.yaml", "openapi.yaml", "main")]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/refs/heads/main/apis/openapi.yaml", "apis/openapi.yaml", "main")]
    [InlineData("https://raw.githubusercontent.com/payments/raw/main/openapi.yaml", "openapi.yaml", "main")]
    [InlineData("https://github.com/payments/order-api/raw/main/apis/open%20api.yaml", "apis/open api.yaml", "main")]
    [InlineData("https://github.com/payments/order-api/raw/refs/tags/v1/openapi.yaml", "openapi.yaml", "v1")]
    [InlineData("https://github.com/payments/order-api/blob/main/openapi.yaml?raw=true", "openapi.yaml", "main")]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/apis/openapi.yaml", "apis/openapi.yaml", null)]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/openapi.yaml?x=1&ref=feature%2Fv2", "openapi.yaml", "feature/v2")]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/openapi.yaml?ref=", "openapi.yaml", null)]
    public void Reads_the_file_and_the_revision_of_a_GitHub_file(string url, string path, string? revision)
    {
        var file = GitHubCom.FileOf(url);

        Assert.Equal((path, revision), (file?.Path, file?.Revision));
        Assert.Equal(GitHubCom.Of(url), file?.Repository);
    }

    [Theory]
    [InlineData("https://github.example/payments/order-api/raw/main/openapi.yaml", "main")]
    [InlineData("https://github.example/raw/payments/order-api/main/openapi.yaml", "main")]
    [InlineData("https://github.example/raw/payments/order-api/refs/heads/main/openapi.yaml", "main")]
    [InlineData("https://github.example/api/v3/repos/payments/order-api/contents/openapi.yaml", null)]
    public void Reads_the_file_of_a_GitHub_Enterprise_Server(string url, string? revision)
    {
        var file = Enterprise.FileOf(url);

        Assert.Equal(("openapi.yaml", revision), (file?.Path, file?.Revision));
    }

    [Theory]
    [InlineData("https://github.com/payments/order-api")]
    [InlineData("https://github.com/payments/order-api/raw/main")]
    [InlineData("https://github.com/payments/order-api/releases/download/openapi.yaml")]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/main")]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/")]
    [InlineData("https://api.github.com/repos/payments/order-api/git/blobs/openapi.yaml")]
    [InlineData("https://github.com/payments/order-api/raw/main/../../../../x/y/raw/main/%2e%2e/openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api?path=/&version=GBmain")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api?path=/apis/../openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api?path=/./openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api?path=/apis%5Copenapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api?path=/apis//openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments%20Team/_git/order-api?path=/openapi.yaml")]
    [InlineData("https://gitlab.com/payments/order-api/raw/main/openapi.yaml")]
    [InlineData("not a url")]
    public void Names_no_file(string url) => Assert.Null(GitHubCom.FileOf(url));

    // EP-007: a tag keeps its kind, which Azure DevOps asks apart; a branch and a commit are told by their text.
    [Theory]
    [InlineData("_git/order-api?path=/openapi.yaml", "openapi.yaml", null)]
    [InlineData("_git/order-api?path=/apis/openapi.yaml&version=GBmain", "apis/openapi.yaml", "main")]
    [InlineData("_git/order-api?path=%2Fapis%2Fopen%20api.yaml&version=GBfeature%2Fv2", "apis/open api.yaml", "feature/v2")]
    [InlineData("_git/order-api?path=/openapi.yaml&version=GTv2.4.0", "openapi.yaml", "refs/tags/v2.4.0")]
    [InlineData("_git/order-api?path=/openapi.yaml&version=GC3f9c2d1", "openapi.yaml", "3f9c2d1")]
    [InlineData("_git/order-api?path=/openapi.yaml&version=main", "openapi.yaml", "main")]
    [InlineData("_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor.version=GBmain&api-version=7.1", "openapi.yaml", "GBmain")]
    [InlineData("_git/order-api?path=/openapi.yaml&version=GC3F9C2D1", "openapi.yaml", "3f9c2d1")]
    [InlineData("_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor.versionType=commit&versionDescriptor.version=3F9C2D1", "openapi.yaml", "3f9c2d1")]
    [InlineData("_git/order-api?path=/openapi.yaml&version=GBRelease", "openapi.yaml", "Release")]
    [InlineData("_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor.versionType=tag&versionDescriptor.version=v2", "openapi.yaml", "refs/tags/v2")]
    [InlineData("_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor.versionType=branch&versionDescriptor.version=main", "openapi.yaml", "main")]
    [InlineData("_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor%5BversionType%5D=tag&versionDescriptor%5Bversion%5D=v2", "openapi.yaml", "refs/tags/v2")]
    [InlineData("_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor[version]=main", "openapi.yaml", "main")]
    public void Reads_the_file_and_the_revision_of_an_Azure_DevOps_file(string address, string path, string? revision)
    {
        var file = GitHubCom.FileOf("https://dev.azure.com/contoso/Payments/" + address);

        Assert.Equal((path, revision), (file?.Path, file?.Revision));
        Assert.Equal(new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api"), file?.Repository);
    }

    [Theory]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml&versionDescriptor.version=main&api-version=7.1", "contoso/Payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items?path=%2Fopenapi.yaml&%24format=octetStream", "contoso/Payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api?path=/openapi.yaml&version=GBmain", "contoso/Payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api", "contoso/Payments/order-api")]
    [InlineData("https://www.Dev.Azure.com:443/contoso/Payments/_GIT/order-api?path=/openapi.yaml", "contoso/Payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Pay%2Dments/_git/order%2Dapi?path=/openapi.yaml", "contoso/Pay-ments/order-api")]
    [InlineData("https://contoso.visualstudio.com/Payments/_git/order-api?path=/openapi.yaml", "contoso/Payments/order-api")]
    [InlineData("https://Contoso.VisualStudio.com/DefaultCollection/Payments/_git/order-api", "contoso/Payments/order-api")]
    [InlineData("https://contoso.visualstudio.com/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml", "contoso/Payments/order-api")]
    public void Reads_the_repository_of_an_Azure_DevOps_file(string url, string repository) =>
        Assert.Equal(new RepositoryName(Forge.AzureDevOps, repository), GitHubCom.Of(url));

    [Theory]
    [InlineData("https://tfs.example.com/tfs/DefaultCollection/Payments/_git/order-api?path=/openapi.yaml", "DefaultCollection/Payments/order-api")]
    [InlineData("https://TFS.example.com:443/tfs/DefaultCollection/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml", "DefaultCollection/Payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api", "contoso/Payments/order-api")]
    public void Reads_the_repository_of_an_Azure_DevOps_Server_file(string url, string repository) =>
        Assert.Equal(new RepositoryName(Forge.AzureDevOps, repository), AzureDevOpsServer.Of(url));

    [Theory]
    [InlineData("https://contracts.example.com/order-api.yaml")]
    [InlineData("https://github.com/payments")]
    [InlineData("https://api.github.com/users/payments")]
    [InlineData("not a url at all")]
    [InlineData("https://github.example/payments/order-api")]
    [InlineData("https://gitlab.com/payments/order-api/-/raw/main/openapi.yaml")]
    [InlineData("http://contracts.example.com/payments/Payments/_git/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/repositories")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git")]
    [InlineData("https://dev.azure.com/contoso/Payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/build/repositories/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/items/order-api")]
    [InlineData("https://dev.azure.com/contoso/_git/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments%20Team/_git/order-api?path=/openapi.yaml")]
    [InlineData("https://visualstudio.com/Payments/_git/order-api")]
    [InlineData("https://contoso.visualstudio.com.example.com/Payments/_git/order-api")]
    [InlineData("https://tfs.example.com/tfs/DefaultCollection/Payments/_git/order-api")]
    public void Names_no_repository_for_any_other_URL(string url) => Assert.Null(GitHubCom.Of(url));

    // github.com and a GitHub Enterprise Server may both hold payments/order-api: while Foundry reads the Enterprise
    // Server, a github.com file is common
    [Theory]
    [InlineData("https://github.com/payments/order-api/raw/main/openapi.yaml")]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/main/openapi.yaml")]
    public void A_github_com_file_names_no_repository_while_Foundry_reads_an_Enterprise_Server(string url)
    {
        Assert.Null(Enterprise.Of(url));
        Assert.Equal(new RepositoryName(Forge.GitHub, "payments/order-api"), GitHubCom.Of(url));
        Assert.Contains("GitHub Enterprise Server", Enterprise.UnnamedReason(url), StringComparison.Ordinal);
    }

    // An Azure DevOps file is never a GitHub repository with similar segments, and a GitHub file never an Azure DevOps one
    [Fact]
    public void Each_URL_names_a_repository_of_its_own_forge()
    {
        Assert.Equal(new RepositoryName(Forge.GitHub, "contoso/payments"), GitHubCom.Of("https://github.com/contoso/Payments/_git/order-api"));
        Assert.Equal(new RepositoryName(Forge.AzureDevOps, "payments/order-api/order-api"), GitHubCom.Of("https://dev.azure.com/payments/order-api/_git/order-api"));
    }

    // The forge resolves . and .. when Microcks fetches the file: a team must not name its own repository in a URL that
    // fetches another team's file. Each segment is decoded apart, so an encoded / stays in one segment
    [Theory]
    [InlineData("https://dev.azure.com/a-org/p/_apis/git/repositories/r/../../../../../contoso/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml")]
    [InlineData("https://dev.azure.com/a-org/p/_git/r/%2E%2E/%2E%2E/%2E%2E/%2E%2E/contoso/Payments/_git/order-api")]
    [InlineData("https://dev.azure.com/../a-org/p/_git/r")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order%2Fapi")]
    [InlineData("https://dev.azure.com/contoso%2FPayments/x/_git/order-api")]
    [InlineData("https://contoso.visualstudio.com/Payments/_git/r/../../../../Other/_git/order-api")]
    [InlineData("https://raw.githubusercontent.com/a-team/r/../../../payments/order-api/main/openapi.yaml")]
    [InlineData("https://github.com/a-team/%2E%2E/payments/order-api/raw/main/openapi.yaml")]
    [InlineData("https://github.com/../a-team/r/raw/main/openapi.yaml")]
    [InlineData("https://api.github.com/repos/a-team/r/contents/../../../../../repos/payments/order-api/contents/openapi.yaml")]
    [InlineData("https://github.com/payments%2Forder-api/x/raw/main/openapi.yaml")]
    [InlineData("https://github.com/payments/order%2Fapi/raw/main/openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items%2F..%2F..%2Fevil?path=/openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api/..;/other")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api/..%5C..%5Cother")]
    [InlineData("https://contoso.visualstudio.com/Payments/_git/order-api/x%5Cy")]
    [InlineData("https://github.com/payments/order-api/raw/main/..;/openapi.yaml")]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/main%2F..%2F..%2Fother/openapi.yaml")]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/..%5Cevil")]
    [InlineData("https://github.com/payments/order-api/raw/main/.../openapi.yaml")]
    public void A_dot_segment_or_an_encoded_slash_names_no_repository(string url)
    {
        Assert.Null(GitHubCom.Of(url));
        Assert.Null(AzureDevOpsServer.Of(url));
    }

    // A dot segment that normalization resolves for good leaves the repository the forge fetches from, whatever the URL starts with
    [Theory]
    [InlineData("https://dev.azure.com/a-org/p/_git/r/./../../../../contoso/Payments/_git/order-api?path=/openapi.yaml", "AZURE_DEVOPS", "contoso/Payments/order-api")]
    [InlineData("https://github.example/raw/a-team/r/../../payments/order-api/main/openapi.yaml", "GITHUB", "payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/./_git/other/../order-api?path=/openapi.yaml", "AZURE_DEVOPS", "contoso/Payments/order-api")]
    [InlineData("https://github.example/payments/./order-api/raw/main/openapi.yaml", "GITHUB", "payments/order-api")]
    [InlineData("https://github.example/api/v3/repos/x/../payments/order-api/contents/openapi.yaml", "GITHUB", "payments/order-api")]
    public void A_resolved_path_names_the_repository_the_forge_fetches(string url, string forge, string repository) =>
        Assert.Equal(new RepositoryName(forge == "GITHUB" ? Forge.GitHub : Forge.AzureDevOps, repository), Enterprise.Of(url));

    // A repository given by its id says nothing of who holds it: with an organization bound to a team, it would give that team any repository
    [Theory]
    [InlineData("https://dev.azure.com/a-org/p/_apis/git/repositories/r/../../../../../contoso/Payments/_apis/git/repositories/order-api/items?path=/openapi.yaml")]
    [InlineData("https://dev.azure.com/a-org/p/_git/r/%2E%2E/%2E%2E/%2E%2E/%2E%2E/contoso/Payments/_git/order-api")]
    [InlineData("https://dev.azure.com/../a-org/p/_git/r")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order%2Fapi")]
    [InlineData("https://dev.azure.com/contoso%2FPayments/x/_git/order-api")]
    [InlineData("https://contoso.visualstudio.com/Payments/_git/r/../../../../Other/_git/order-api")]
    [InlineData("https://raw.githubusercontent.com/a-team/r/../../../payments/order-api/main/openapi.yaml")]
    [InlineData("https://github.com/a-team/%2E%2E/payments/order-api/raw/main/openapi.yaml")]
    [InlineData("https://github.com/../a-team/r/raw/main/openapi.yaml")]
    [InlineData("https://api.github.com/repos/a-team/r/contents/../../../../../repos/payments/order-api/contents/openapi.yaml")]
    [InlineData("https://github.com/payments%2Forder-api/x/raw/main/openapi.yaml")]
    [InlineData("https://github.com/payments/order%2Fapi/raw/main/openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/repositories/order-api/items%2F..%2F..%2Fevil?path=/openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api/..;/other")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/order-api/..%5C..%5Cother")]
    [InlineData("https://contoso.visualstudio.com/Payments/_git/order-api/x%5Cy")]
    [InlineData("https://github.com/payments/order-api/raw/main/..;/openapi.yaml")]
    [InlineData("https://raw.githubusercontent.com/payments/order-api/main%2F..%2F..%2Fother/openapi.yaml")]
    [InlineData("https://api.github.com/repos/payments/order-api/contents/..%5Cevil")]
    [InlineData("https://github.com/payments/order-api/raw/main/.../openapi.yaml")]
    [InlineData("https://dev.azure.com/a-org/p/_git/r/./../../../../contoso/Payments/_git/order-api?path=/openapi.yaml, AZURE_DEVOPS, contoso/Payments/order-api")]
    [InlineData("https://github.example/raw/a-team/r/../../payments/order-api/main/openapi.yaml, GITHUB, payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/./_git/other/../order-api?path=/openapi.yaml, AZURE_DEVOPS, contoso/Payments/order-api")]
    [InlineData("https://github.example/payments/./order-api/raw/main/openapi.yaml, GITHUB, payments/order-api")]
    [InlineData("https://github.example/api/v3/repos/x/../payments/order-api/contents/openapi.yaml, GITHUB, payments/order-api")]
    [InlineData("https://dev.azure.com/contoso/Payments/_apis/git/repositories/3411ebc1-d5aa-464f-9615-0b527bc66719/items?path=/openapi.yaml")]
    [InlineData("https://dev.azure.com/contoso/Payments/_git/3411EBC1-D5AA-464F-9615-0B527BC66719")]
    public void A_repository_given_by_its_id_names_none(string url) => Assert.Null(GitHubCom.Of(url));

    [Theory]
    [InlineData("https://gitlab.com/payments/order-api/-/raw/main/openapi.yaml?private_token=secret", "its host gitlab.com is neither GitHub nor Azure DevOps")]
    [InlineData("https://dev.azure.com/contoso/Payments%20Team/_git/order-api?token=secret", "its path on dev.azure.com names no repository")]
    [InlineData("https://raw.githubusercontent.com/a/../../b", "its path on raw.githubusercontent.com names no repository")]
    [InlineData("https://api.github.com/users/payments", "its path on api.github.com names no repository")]
    [InlineData("https://tfs.example.com/tfs/C/P/_git/r%20x", "its path on tfs.example.com names no repository")]
    [InlineData("https://contoso.visualstudio.com/P/_git/r%20x", "its path on contoso.visualstudio.com names no repository")]
    [InlineData("not a url at all", "its URL is not readable")]
    public void Says_why_an_importer_names_no_repository_without_its_URL(string url, string reason)
    {
        var said = AzureDevOpsServer.UnnamedReason(url);

        Assert.StartsWith(reason, said, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", said, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://tfs.example.com:8443/tfs/DefaultCollection/Payments/_git/order-api")]
    [InlineData("https://tfs.example.com/other/DefaultCollection/Payments/_git/order-api")]
    [InlineData("https://tfs.example.com/tfsx/DefaultCollection/Payments/_git/order-api")]
    [InlineData("https://tfs.example.com/tfs/DefaultCollection/Payments/order-api/_git")]
    public void An_Azure_DevOps_Server_names_only_the_repositories_under_its_URL(string url) => Assert.Null(AzureDevOpsServer.Of(url));
}
