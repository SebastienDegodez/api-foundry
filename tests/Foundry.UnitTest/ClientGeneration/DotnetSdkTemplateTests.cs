using System.Xml.Linq;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The model of the .NET project of an SDK repository (EP-007) written for a hostile contract: its title, its version, the name
/// of its operation and of its example hold quotes, a backslash, a line break, XML, an XML comment end and a placeholder of
/// the model. Each lands escaped for where it lands (XML, XML comment, C# string, C# documentation comment, comment or text of
/// one line), never filled in again, so that every file keeps its structure; the contract is named from letters, digits and
/// hyphens; the operation named with a leading digit is a C# identifier and its integer parameter is given as a number. A
/// contract without an example of a 2xx answer gets a test of the request adapter, never of a member Kiota keeps protected.
/// Their build is proven with Kiota by SdkRepositoryProofTests.
/// </summary>
public sealed class DotnetSdkTemplateTests
{
    private const string Title = "Hostile\" --> </Description><Evil/> {{Project}} \\\n# injected: true";
    private const string Version = "1.0\"\n<v>";
    private const string OneLineTitle = "Hostile\" --> </Description><Evil/> {{Project}} \\ # injected: true";

    private static readonly SdkRegenerationSettings Foundry = new("https://foundry.acme.example/it's", "1.2.3");

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference");

    [Fact]
    public void A_hostile_title_is_XML_text_in_the_project_and_never_closes_its_comment()
    {
        var project = XDocument.Parse(File(Hostile(), "src/HostileDescriptionEvilProjectInjectedTrue.Client/HostileDescriptionEvilProjectInjectedTrue.Client.csproj"));

        Assert.Equal("The .NET client of " + OneLineTitle + ", written by Kiota.", project.Descendants("Description").Single().Value);
        Assert.Equal(["Microsoft.NET.Sdk"], project.Root!.Attributes("Sdk").Select(attribute => attribute.Value));
        Assert.DoesNotContain("--", Assert.Single(project.Root.Nodes().OfType<XComment>()).Value, StringComparison.Ordinal);
        Assert.Empty(project.Descendants("Evil"));
        XDocument.Parse(File(Hostile(), "tests/HostileDescriptionEvilProjectInjectedTrue.Client.Tests/HostileDescriptionEvilProjectInjectedTrue.Client.Tests.csproj"));
    }

    [Fact]
    public void A_hostile_title_and_version_are_C_sharp_strings_of_the_tests_and_never_filled_in_again()
    {
        var tests = CSharpSyntaxTree.ParseText(cancellationToken: TestContext.Current.CancellationToken, text: File(Hostile(), "tests/HostileDescriptionEvilProjectInjectedTrue.Client.Tests/MockTests.cs"));
        var root = tests.GetRoot(TestContext.Current.CancellationToken);

        Assert.Empty(tests.GetDiagnostics(TestContext.Current.CancellationToken));
        var endpoint = root.DescendantNodes().OfType<InvocationExpressionSyntax>().Single(call => call.Expression.ToString() == "microcks.GetRestMockEndpoint");
        Assert.Equal([Title, Version], endpoint.ArgumentList.Arguments.Select(argument => ((LiteralExpressionSyntax)argument.Expression).Token.ValueText));
        Assert.Equal(["MockTests", "StatusRecorder"], root.DescendantNodes().OfType<ClassDeclarationSyntax>().Select(type => type.Identifier.Text));
        Assert.All(root.DescendantTrivia().Where(trivia => trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)),
            comment => Assert.DoesNotContain("<Evil/>", comment.ToFullString(), StringComparison.Ordinal));
    }

    [Fact]
    public void The_operation_named_with_a_leading_digit_is_an_identifier_and_its_integer_parameter_a_number()
    {
        var root = CSharpSyntaxTree.ParseText(cancellationToken: TestContext.Current.CancellationToken, text: File(Hostile(), "tests/HostileDescriptionEvilProjectInjectedTrue.Client.Tests/MockTests.cs")).GetRoot(TestContext.Current.CancellationToken);

        var test = Assert.Single(root.DescendantNodes().OfType<MethodDeclarationSyntax>(), method => method.AttributeLists.ToString().Contains("Fact", StringComparison.Ordinal));
        Assert.Equal("_2faVerify_answers_its_example_NominalSummaryB", test.Identifier.Text);
        Assert.Contains(test.Body!.DescendantNodes().OfType<ElementAccessExpressionSyntax>(), access => access.ArgumentList.ToString() == "[42]");
        Assert.Contains("nominal&quot; &lt;/summary&gt; &lt;b&gt;&amp;", test.GetLeadingTrivia().ToFullString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_hostile_title_stays_a_comment_of_one_line_in_the_CI_the_program_and_the_texts()
    {
        var files = Hostile();
        var ci = new YamlStream();
        ci.Load(new StringReader(File(files, ".github/workflows/ci.yml")));

        Assert.Equal(["name", "on", "permissions", "jobs"], ((YamlMappingNode)ci.Documents[0].RootNode).Children.Keys.Select(key => key.ToString()));
        Assert.Empty(CSharpSyntaxTree.ParseText(cancellationToken: TestContext.Current.CancellationToken, text: File(files, "tests/HostileDescriptionEvilProjectInjectedTrue.Client.AotCheck/Program.cs")).GetDiagnostics(TestContext.Current.CancellationToken));
        Assert.Equal(2, File(files, "tests/HostileDescriptionEvilProjectInjectedTrue.Client.AotCheck/Program.cs").TrimEnd('\n').Split('\n').Length);
        Assert.All(["README.md", "CHANGELOG.md", "src/HostileDescriptionEvilProjectInjectedTrue.Client/Custom/README.md"],
            path => Assert.DoesNotContain(File(files, path).Split('\n'), line => line.StartsWith("# injected", StringComparison.Ordinal)));
        Assert.Contains("contract/hostile-description-evil-project-injected-true.yaml", files.All.Select(file => file.Path));
    }

    // EP-007: the workflow that regenerates the client, with the least rights, and no text of an event in a command.
    [Fact]
    public void The_regeneration_holds_the_least_rights_and_writes_neither_an_event_nor_a_title_in_a_command()
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(File(Hostile(), ".github/workflows/regenerate.yml")));
        var workflow = (YamlMappingNode)stream.Documents[0].RootNode;
        var job = (YamlMappingNode)Assert.Single(((YamlMappingNode)workflow.Children["jobs"]).Children).Value;
        var steps = ((YamlSequenceNode)job.Children["steps"]).Children.Cast<YamlMappingNode>().ToList();

        Assert.Equal(["name", "on", "permissions", "concurrency", "jobs"], workflow.Children.Keys.Select(key => key.ToString()));
        Assert.Equal(["repository_dispatch", "schedule", "workflow_dispatch"], ((YamlMappingNode)workflow.Children["on"]).Children.Keys.Select(key => key.ToString()));
        Assert.Empty(((YamlMappingNode)workflow.Children["permissions"]).Children);
        Assert.Equal(["contents: write", "pull-requests: write", "actions: write", "id-token: write"], ((YamlMappingNode)job.Children["permissions"]).Children.Select(right => right.Key + ": " + right.Value));
        Assert.All(steps.Where(step => step.Children.ContainsKey("run")), step => Assert.DoesNotContain("${{", step.Children["run"].ToString(), StringComparison.Ordinal));
        Assert.All(steps.Where(step => step.Children.ContainsKey("uses")), step => Assert.Matches("^actions/[a-z-]+@[0-9a-f]{40}$", step.Children["uses"].ToString()));
        Assert.Equal("${{ vars.FOUNDRY_URL || 'https://foundry.acme.example/it%27s' }}", Variable(steps, "FOUNDRY_URL"));
        Assert.Equal("${{ vars.FOUNDRY_CLI_VERSION || '1.2.3' }}", Variable(steps, "FOUNDRY_CLI_VERSION"));
        Assert.DoesNotContain(steps.SelectMany(step => step.Children), member => member.Value.ToString().Contains("secrets.", StringComparison.Ordinal));
    }

    [Fact]
    public void A_Foundry_without_a_public_address_leaves_it_to_the_variable_of_the_repository()
    {
        var settings = SdkRegenerationSettings.Of(null);
        var files = SdkTemplate.CreatedOnce(new SdkTemplate(SdkProject.Of(new SdkTarget(new ApiName("acme-ledger"), ClientLanguage.CSharp)),
            new SdkContract(ApiIdentity.Of("acme-ledger", "1.0.0"), System.IO.File.ReadAllText(Path.Combine(Contracts, "acme-ledger-1.0.0.yaml"))), new PinnedKiota(), settings), Forge.GitHub);

        Assert.Contains("FOUNDRY_URL: ${{ vars.FOUNDRY_URL || '' }}", File(files, ".github/workflows/regenerate.yml"), StringComparison.Ordinal);
        Assert.Matches(@"^\d+\.\d+\.\d+", settings.Version);
        Assert.DoesNotContain("+", settings.Version, StringComparison.Ordinal);
    }

    [Fact]
    public void A_hostile_title_stays_a_comment_of_the_pipeline_of_Azure_DevOps()
    {
        var pipeline = File(Created(Title, Version, "sdk-hostile-1.0.yaml", Forge.AzureDevOps), "azure-pipelines.yml");
        var stream = new YamlStream();
        stream.Load(new StringReader(pipeline));

        Assert.StartsWith("# The pipeline of the client of " + OneLineTitle, pipeline, StringComparison.Ordinal);
        Assert.Equal(["trigger", "pool", "jobs"], ((YamlMappingNode)stream.Documents[0].RootNode).Children.Keys.Select(key => key.ToString()));
    }

    // Azure DevOps reads what a step is from its first key.
    [Fact]
    public void Each_step_of_the_pipeline_of_Azure_DevOps_starts_with_what_it_runs()
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(File(Created("acme-ledger", "1.0.0", "acme-ledger-1.0.0.yaml", Forge.AzureDevOps), "azure-pipelines.yml")));
        var jobs = ((YamlSequenceNode)((YamlMappingNode)stream.Documents[0].RootNode).Children["jobs"]).Children.Cast<YamlMappingNode>();

        Assert.Equal([["checkout", "task", "bash", "bash"], ["checkout", "task", "bash", "bash"]],
            jobs.Select(job => ((YamlSequenceNode)job.Children["steps"]).Children.Cast<YamlMappingNode>().Select(step => step.Children.First().Key.ToString()).ToArray()));
    }

    [Fact]
    public void A_contract_without_an_example_of_a_2xx_answer_gets_a_test_of_the_request_adapter_aimed_at_the_mock()
    {
        var files = Created("acme-ledger", "1.0.0", "acme-ledger-1.0.0.yaml");
        var tests = CSharpSyntaxTree.ParseText(cancellationToken: TestContext.Current.CancellationToken, text: File(files, "tests/AcmeLedger.Client.Tests/MockTests.cs"));

        Assert.Empty(tests.GetDiagnostics(TestContext.Current.CancellationToken));
        var test = Assert.Single(tests.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<MethodDeclarationSyntax>(), method => method.AttributeLists.ToString().Contains("Fact", StringComparison.Ordinal));
        Assert.Equal("The_client_is_aimed_at_the_mock_of_AcmeLedger", test.Identifier.Text);
        Assert.Contains("Assert.Equal(MockEndpoint(), adapter.BaseUrl);", test.Body!.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("RequestAdapter", test.Body.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("line", "a\r\nb\u2028c\td", "a  b c d")]
    [InlineData("xml", "<a href=\"x\">&'</a>", "&lt;a href=&quot;x&quot;&gt;&amp;&apos;&lt;/a&gt;")]
    [InlineData("xmlComment", "a --> b ---", "a - -> b - - - ")]
    [InlineData("cs", "a\"b\\c\n\u2029", "a\\\"b\\\\c\\u000a\\u2029")]
    [InlineData("doc", "</summary>\n", "&lt;/summary&gt; ")]
    public void A_declared_text_is_escaped_for_where_it_lands(string escape, string text, string escaped) =>
        Assert.Equal(escaped, Escaped.As(escape, text));

    [Fact]
    public void A_placeholder_that_writes_a_declared_text_unescaped_or_names_no_value_is_refused()
    {
        var values = new TemplateValues(new Dictionary<string, string> { ["Project"] = "A.Client" }, new Dictionary<string, string> { ["Api"] = "{{Project}}" });

        Assert.Equal("A.Client {{Project}}", values.Fill("{{Project}} {{Api|line}}", "t"));
        Assert.Equal("t writes Api unescaped", Assert.Throws<InvalidOperationException>(() => values.Fill("{{Api}}", "t")).Message);
        Assert.Equal("t names no value Other", Assert.Throws<InvalidOperationException>(() => values.Fill("{{Other|line}}", "t")).Message);
        Assert.Equal("No escape html", Assert.Throws<InvalidOperationException>(() => values.Fill("{{Api|html}}", "t")).Message);
    }

    private static string Variable(IEnumerable<YamlMappingNode> steps, string name) => Assert.Single(steps
        .Where(step => step.Children.ContainsKey("env"))
        .SelectMany(step => ((YamlMappingNode)step.Children["env"]).Children), variable => variable.Key.ToString() == name).Value.ToString();

    private static SdkFiles Hostile() => Created(Title, Version, "sdk-hostile-1.0.yaml");

    private static SdkFiles Created(string api, string version, string contract) => Created(api, version, contract, Forge.GitHub);

    private static SdkFiles Created(string api, string version, string contract, Forge forge) =>
        SdkTemplate.CreatedOnce(new SdkTemplate(SdkProject.Of(new SdkTarget(new ApiName(api), ClientLanguage.CSharp)),
            new SdkContract(ApiIdentity.Of(api, version), System.IO.File.ReadAllText(Path.Combine(Contracts, contract))), new PinnedKiota(), Foundry), forge);

    private static string File(SdkFiles files, string path) => Assert.Single(files.All, file => file.Path == path).Content;
}
