using Foundry.Application.Catalogue;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The check of the workflow Foundry delivers to the sandbox repository (FR-604), run by the command of the workflow on the merge
/// of a pull request in a git repository of the test, without Microcks nor any secret: it takes what Foundry writes, and refuses
/// whatever another person could slip in, whose names and texts never become a command.
/// </summary>
public sealed class SandboxWorkflowCheckTest
{
    private const string Contract = "mocks/" + FilledSandbox.Mock + "/openapi.json";
    private const string Examples = "mocks/" + FilledSandbox.Mock + "/examples.yaml";

    [Fact]
    public async Task What_Foundry_writes_and_what_it_removes_pass()
    {
        using var sandbox = await FilledSandbox.OfAsync(new Dictionary<string, string>());

        Assert.True(await sandbox.ChecksAsync(FilledSandbox.Mocks("2.4.0"), []), sandbox.Log);
        Assert.Contains("checked " + FilledSandbox.Mock, sandbox.Log, StringComparison.Ordinal);
        Assert.True(await sandbox.ChecksAsync([], [Contract, Examples]), sandbox.Log);
        Assert.Contains("0 written, 1 removed", sandbox.Log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_files_a_repository_is_created_with_pass_whatever_their_case()
    {
        using var sandbox = await FilledSandbox.OfAsync(new Dictionary<string, string>());

        Assert.True(await sandbox.ChecksAsync([new SandboxText("readme.txt", "x"), new SandboxText("License", "x"), new SandboxText("CODEOWNERS", "x"), new SandboxText(".gitignore", "x")], []), sandbox.Log);
    }

    [Theory]
    [InlineData("src/main.py", "print()", "src?main.py: not a file of a repository dedicated to the mocks")]
    [InlineData("MOCKS/" + FilledSandbox.Mock + "/openapi.json", "{}", "MOCKS?" + FilledSandbox.Mock + "?openapi.json: not a file of a repository dedicated to the mocks")]
    [InlineData(".GitHub/workflows/other.yml", "on: push", ".GitHub?workflows?other.yml: not a file of a repository dedicated to the mocks")]
    [InlineData("README/main.py", "print()", "README?main.py: not a file of a repository dedicated to the mocks")]
    [InlineData("mocks/README.md", "# mocks", "mocks/README.md: not the name of a mock")]
    [InlineData("mocks/acme--Lumen Bank/openapi.json", "{}", "mocks/acme--Lumen?Bank: not the name of a mock")]
    [InlineData("mocks/acme--lumen-bank/openapi.json", "{}", "mocks/acme--lumen-bank: holds something else than openapi.json and examples.yaml")]
    [InlineData("mocks/" + FilledSandbox.Mock + "/notes.txt", "x", "mocks/" + FilledSandbox.Mock + ": holds something else than openapi.json and examples.yaml")]
    [InlineData("mocks/$(touch pwned)--b/openapi.json", "{}", "mocks/??touch?pwned?--b: not the name of a mock")]
    [InlineData("::set-env name=PATH::evil", "x", "::set-env")]
    public async Task A_file_that_is_no_mock_is_refused_and_its_name_is_never_a_command(string path, string text, string reason)
    {
        using var sandbox = await FilledSandbox.OfAsync(new Dictionary<string, string>());

        Assert.False(await sandbox.ChecksAsync([new SandboxText(path, text)], []));

        Assert.Contains(reason.Replace("::set-env", "??set-env?name?PATH??evil: not a file", StringComparison.Ordinal), sandbox.Log, StringComparison.Ordinal);
        Assert.DoesNotContain(await sandbox.FilesAsync(), file => file.Contains("pwned", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(Contract, "\"title\":\"acme-payments--lumen-bank\"", "\"title\":\"acme-payments\"", "its title is not the name of its folder")]
    [InlineData(Contract, "\"partner-mock\"", "\"other\"", "does not carry the label of the mocks")]
    [InlineData(Contract, "\"JSON_BODY\"", "\"SCRIPT\"", "a dispatcher is not one of")]
    [InlineData(Contract, "#/components/schemas/", "https://evil.example/", "a reference names nothing in the contract")]
    [InlineData(Contract, "{\"openapi\"", "{{\"openapi\"", "not JSON")]
    [InlineData(Contract, "\"openapi\":\"3", "\"openapi\":\"2", "not an OpenAPI 3 contract")]
    [InlineData(Examples, "12500", "99999", "is not the one its contract was written with")]
    [InlineData(Examples, "kind: APIExamples", "kind: APIMetadata", "not written as Foundry writes it")]
    [InlineData(Examples, "\"version\":\"2.3.0\"", "\"version\":\"9.9.9\"", "is of another mock than its contract")]
    public async Task A_mock_another_person_changed_is_refused(string path, string former, string changed, string reason)
    {
        using var sandbox = await FilledSandbox.OfAsync(new Dictionary<string, string>());
        var text = FilledSandbox.Mocks("2.3.0").Single(file => file.Path == path).Text;
        Assert.Contains(former, text, StringComparison.Ordinal);

        Assert.False(await sandbox.ChecksAsync([new SandboxText(path, text.Replace(former, changed, StringComparison.Ordinal))], []));

        Assert.Contains(reason, sandbox.Log, StringComparison.Ordinal);
    }
}
