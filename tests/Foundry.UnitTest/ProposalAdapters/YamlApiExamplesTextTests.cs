using Foundry.Application.PipelineGeneration;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The text merge of the API's examples file (#624) on the layouts the scenarios of examples-merge.feature do not meet:
/// each expected text is the one merge-examples.py of microcks-agentic-toolkit gives on the same files.
/// </summary>
public sealed class YamlApiExamplesTextTests
{
    private const string Head = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Accounts\n  version: \"1.0\"\n";

    private const string Proposal = Head + """
        operations:
          GET /a:
            nominal:
              response:
                status: "200"
            declared-error-404:
              response:
                status: "404"

        """;

    private const string Both = """
          GET /a:
            nominal:
              response:
                status: "200"
            declared-error-404:
              response:
                status: "404"

        """;

    private static readonly OperationKey A = new("GET /a");

    private static readonly ApiIdentity Accounts = ApiIdentity.Of("Accounts", "1.0");

    private readonly YamlApiExamplesText text = new();

    [Fact]
    public void An_example_joins_its_operation_at_the_indentation_of_the_file()
    {
        const string Target = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n    name: Accounts\n    version: \"1.0\"\noperations:\n    GET /a:\n        nominal:\n            response:\n                status: \"200\"\n";

        var merged = text.Merged(Accounts, Target, Proposal, [new NamedExample(A, "declared-error-404")]);

        Assert.Equal(Target + "        declared-error-404:\n          response:\n            status: \"404\"\n", merged);
    }

    [Fact]
    public void An_example_joins_a_file_indented_less_than_the_proposal_at_the_files_indentation()
    {
        const string Target = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n name: Accounts\n version: \"1.0\"\noperations:\n GET /a:\n  nominal:\n   response:\n    status: \"200\"\n";

        var merged = text.Merged(Accounts, Target, Proposal, [new NamedExample(A, "declared-error-404")]);

        Assert.Equal(Target + "  declared-error-404:\n    response:\n      status: \"404\"\n", merged);
    }

    [Fact]
    public void A_new_file_starts_with_the_toolkits_header_line_and_holds_only_the_added_examples_of_an_operation()
    {
        var merged = text.Merged(Accounts, null, Proposal, [new NamedExample(A, "declared-error-404")]);

        Assert.Equal("# Proposed by API Foundry (level 1), review needed.\n" + Head + "operations:\n  GET /a:\n    declared-error-404:\n      response:\n        status: \"404\"\n", merged);
    }

    [Theory]
    [InlineData(Head + "operations: {}\n", Head)]
    [InlineData("apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Accounts\n  version: \"1.0\"", Head)]
    public void New_operations_go_under_an_operations_without_any_or_a_new_one(string target, string kept)
    {
        var merged = text.Merged(Accounts, target, Proposal, [new NamedExample(A, "nominal"), new NamedExample(A, "declared-error-404")]);

        Assert.Equal(kept + "operations:\n" + Both, merged);
    }

    [Theory]
    [InlineData(Head + "operations: {GET /b: {}}\n")]
    [InlineData(Head + "operations:\n  GET /a: {nominal: {response: {status: \"200\"}}}\n")]
    [InlineData("- not\n- a mapping\n")]
    [InlineData(Head + "operations: {}\n---\n" + Head)]
    public void A_file_the_text_merge_cannot_handle_is_refused(string target) =>
        Assert.Throws<ExamplesFileNotMergeableException>(() => text.Merged(Accounts, target, Proposal, [new NamedExample(A, "declared-error-404")]));

    [Fact]
    public void An_apiexamples_text_names_its_api_and_its_examples_held_at_its_path()
    {
        var file = text.Read("apis/accounts/examples.yaml", Proposal);

        Assert.NotNull(file);
        Assert.Equal(ApiIdentity.Of("Accounts", "1.0"), file.Api);
        Assert.Equal(
            [new HeldExample(new NamedExample(A, "nominal"), "apis/accounts/examples.yaml"), new HeldExample(new NamedExample(A, "declared-error-404"), "apis/accounts/examples.yaml")],
            file.Examples);
    }

    [Theory]
    [InlineData("openapi: 3.0.3\ninfo:\n  title: Accounts\n")]
    [InlineData("kind: APIMetadata\nmetadata:\n  name: Accounts\n")]
    [InlineData("kind: [APIExamples\n")]
    [InlineData("kind: APIExamples\n---\nkind: APIExamples\n")]
    public void Any_other_text_is_no_apiexamples_file(string content) => Assert.Null(text.Read("apis/accounts/other.yaml", content));
}
