using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the model of an SDK repository (<see cref="SdkTemplate"/>) has of its own in Python (P4.10): a package described by its
/// <c>pyproject.toml</c>, installed and tested by pip alone (Q1), its tests in pytest. It asks for the packages Kiota lists for its client, up to
/// their next major version. On GitHub only: Azure DevOps is refused when the repository is given.
/// </summary>
internal static class PythonSdkTemplate
{
    private const string Pytest = "9.2.0";
    private const string Testcontainers = "4.16.0";

    /// <summary>The oldest Python the libraries of Kiota support, and the last one these versions are tried on.</summary>
    private const string Oldest = "3.10";
    private const string Latest = "3.13";

    public static SdkFiles CreatedOnce(SdkTemplate template)
    {
        var project = template.Project;
        var values = template.ValuesFor(Forge.GitHub, ValuesOf(template));
        return new SdkFiles(
        [
            new SdkFile(project.File, template.Render("pyproject.toml", values)),
            new SdkFile(project.Folder + "/__init__.py", template.Render("package.txt", values)),
            new SdkFile(project.Custom + "/README.md", template.Render("Custom-README.md", values)),
            new SdkFile(project.Contract, template.Contract.Content),
            new SdkFile(project.Tests + "/test_mock.py", template.Render("test_mock.txt", values)),
            .. template.GitHubWorkflows(values),
            .. template.Toolchain(),
            new SdkFile("README.md", template.Render("README.md", values)),
            new SdkFile(SdkProject.Changelog, template.Render("CHANGELOG.md", values)),
        ]);
    }

    private static Dictionary<string, string> ValuesOf(SdkTemplate template)
    {
        var (project, call) = (template.Project, NominalCall.Of(template.Contract.Content, KiotaSyntax.Python));
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Distribution"] = project.Value.Replace('_', '-'),
            ["ClientModule"] = PythonKiotaSyntax.ModuleOf(project.ClassName),
            ["KiotaPackages"] = string.Concat(template.Pinned.PackagesOf(ClientLanguage.Python)
                .Select(package => $"    \"{Escaped.CSharp(package.Name)}>={Escaped.CSharp(package.Version)},<{NextMajor(package.Version)}\",\n")),
            ["PytestVersion"] = Pytest,
            ["TestcontainersVersion"] = Testcontainers,
            ["OldestPython"] = Oldest,
            ["LatestPython"] = Latest,
            ["ModelImport"] = call?.Body is { Model: { } model } ? $"from {project.Namespace}.models.{PythonKiotaSyntax.ModuleOf(model)} import {model} as Body\n" : string.Empty,
            ["Test"] = call is null ? Aimed(project) : Test(call, project),
        };
    }

    private static string NextMajor(string version) => (int.Parse(version.Split('.')[0], System.Globalization.CultureInfo.InvariantCulture) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Aimed(SdkProject project) => $$"""
        def test_the_client_is_aimed_at_the_mock(mock):
            # The contract has no example of a 2xx answer this test could call it with: add your own.
            client = {{project.ClassName}}(adapter(mock, []))

            assert client.request_adapter.base_url == mock

        """;

    /// <summary>The test of the nominal call of the contract on its mock; the JSON of an example holds no quote of its own that would close the string.</summary>
    private static string Test(NominalCall call, SdkProject project)
    {
        var (body, argument) = call.Body is { Model: { } model }
            ? ($"    body = parsed(r'''{call.Body.Json}''', Body)\n", "body")
            : (string.Empty, string.Empty);
        return $$"""
            def test_{{Named(call.Operation)}}_answers_its_example(mock):
                # {{Escaped.Line(call.Operation)}} answers its example "{{Escaped.Line(call.Example)}}" on the mock.
                statuses = []
                client = {{project.ClassName}}(adapter(mock, statuses))
            {{body}}
                answer = asyncio.run(client{{call.Builder}}.{{call.Method}}({{argument}}))

                assert statuses == [{{call.Status}}]
                assert written(answer) == json.loads(r'''{{call.Answer}}''')

            """;
    }

    /// <summary>The name of an operation as part of the name of a function: its letters and digits of ASCII, in lower case.</summary>
    private static string Named(string operation) =>
        string.Join('_', string.Concat(operation.Select(character => char.IsAsciiLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ')).Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
