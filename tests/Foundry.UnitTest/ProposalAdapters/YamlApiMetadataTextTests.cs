using Foundry.Application.PipelineGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiMetadata;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The text merge of the API's APIMetadata file (#626 AC-07) on the layouts the scenarios of pipeline-dispatchers.feature
/// do not meet: a dispatcher joins the operations as the generation wrote it, at the indentation of the file, before its
/// document end; an operation the file names without a dispatcher takes it; an entry the file names is never added again;
/// a flow mapping is refused. Only an operation with a dispatcher counts as fixed.
/// </summary>
public sealed class YamlApiMetadataTextTests
{
    private const string Head = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: Quotes\n  version: \"1.0\"\n";

    private const string Proposal = Head + "operations:\n  GET /a:\n    dispatcher: JS\n    dispatcherRules: |-\n      if (a) return \"b\";\n      return \"nominal\";\n...\n";

    private static readonly OperationKey A = new("GET /a");

    private readonly YamlApiMetadataText text = new();

    [Fact]
    public void A_new_dispatcher_joins_the_operations_before_the_document_end_and_every_character_of_the_file_stays()
    {
        const string Target = "# Karim's dispatchers\n" + Head + "operations:\n  \"GET /b\": # by hand\n    dispatcher: URI_PARTS\n    dispatcherRules: id\n...\n";

        var merged = text.Merged(Target, Proposal, [A]);

        Assert.Equal(
            "# Karim's dispatchers\n" + Head + "operations:\n  \"GET /b\": # by hand\n    dispatcher: URI_PARTS\n    dispatcherRules: id\n"
            + "  GET /a:\n    dispatcher: JS\n    dispatcherRules: |-\n      if (a) return \"b\";\n      return \"nominal\";\n...\n",
            merged);
    }

    [Fact]
    public void An_operation_the_file_names_without_a_dispatcher_takes_it_at_its_indentation()
    {
        const string Target = Head + "operations:\n    GET /a:\n        delay: 10\n";

        var merged = text.Merged(Target, Proposal, [A]);

        Assert.Equal(Target + "        dispatcher: JS\n        dispatcherRules: |-\n          if (a) return \"b\";\n          return \"nominal\";\n", merged);
    }

    [Fact]
    public void An_entry_the_operation_already_names_is_not_added_again()
    {
        const string Target = Head + "operations:\n  GET /a:\n    dispatcherRules: kept\n";

        var merged = text.Merged(Target, Proposal, [A]);

        Assert.Equal(Target + "    dispatcher: JS\n", merged);
    }

    [Fact]
    public void An_operation_written_as_a_flow_mapping_is_refused()
    {
        const string Target = Head + "operations:\n  GET /a: {delay: 10}\n";

        Assert.Throws<ExamplesFileNotMergeableException>(() => text.Merged(Target, Proposal, [A]));
    }

    [Fact]
    public void With_no_file_the_file_is_the_proposal() => Assert.Equal(Proposal, text.Merged(null, Proposal, [A]));

    [Fact]
    public void Only_an_operation_of_an_apimetadata_document_with_a_dispatcher_is_fixed()
    {
        const string Content = Head + "operations:\n  GET /a:\n    dispatcher: JS\n  GET /b:\n    delay: 10\n  GET /c:\n    dispatcher: \"\"\n"
            + "---\napiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\noperations:\n  GET /d:\n    dispatcher: JS\n";

        Assert.Equal([A], text.FixedOperations(Content));
        Assert.Empty(text.FixedOperations("operations: [unclosed\n"));
    }
}
