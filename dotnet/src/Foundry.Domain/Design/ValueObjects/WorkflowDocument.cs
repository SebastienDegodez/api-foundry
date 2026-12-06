using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The Arazzo 1.1 document of a built workflow (E3.3), as a generated document tree: <c>arazzo</c>, <c>info</c>, the
/// contract as its one OpenAPI source description and the workflow with its steps. Only names, runtime expressions and
/// enumerated values are written, never an example's value nor a step's text (§11 Données).
/// </summary>
public sealed record WorkflowDocument(DocumentMapping Mapping)
{
    internal const int LongestTitle = 120;
    private const string Version = "1.1.0";
    private const string WorkflowVersion = "1.0.0";

    public static WorkflowDocument Of(ScenarioWorkflow workflow, WorkflowSource source) =>
        Of(workflow, source, WorkflowMark.Scenario(workflow));

    /// <summary>The document of a built workflow, its workflow marked with what it is built from.</summary>
    public static WorkflowDocument Of(ScenarioWorkflow workflow, WorkflowSource source, WorkflowMark mark)
    {
        var document = new OrderedDictionary<string, IDocumentNode>
        {
            ["arazzo"] = new DocumentText(Version),
            ["info"] = MappingOf("title", new DocumentText(Title(workflow.Heading)), "version",
                new DocumentText(WorkflowVersion)),
            ["sourceDescriptions"] = new DocumentSequence(new IDocumentNode[]
            {
                MappingOf("name", new DocumentText(source.Name), "url", new DocumentText(source.Location), "type",
                    new DocumentText("openapi")),
            }.ToValueList()),
            ["workflows"] = new DocumentSequence(new IDocumentNode[] { Workflow(workflow, source, mark) }.ToValueList()),
        };
        return new WorkflowDocument(new DocumentMapping(document));
    }

    private static string Title(WorkflowHeading heading)
    {
        var name = PlainText.Strip(heading.Title.Name);
        return SafeName.Writable(name, LongestTitle) ? name : heading.Id.Value;
    }

    private static DocumentMapping Workflow(ScenarioWorkflow workflow, WorkflowSource source, WorkflowMark mark)
    {
        var entries = new OrderedDictionary<string, IDocumentNode>
        {
            ["workflowId"] = new DocumentText(workflow.Heading.Id.Value),
            [mark.Name] = new DocumentText(mark.Value),
        };
        var steps = workflow.Steps.Steps.Select(step => step.Verdict).OfType<GroundedStep>().ToList();
        entries["steps"] = new DocumentSequence(
            steps.Select<GroundedStep, IDocumentNode>(step => Step(step, workflow.Steps, source)).ToValueList());
        return new DocumentMapping(entries);
    }

    private static DocumentMapping Step(GroundedStep step, WorkflowSteps steps, WorkflowSource source)
    {
        var entries = new OrderedDictionary<string, IDocumentNode>();
        var operation = step.Call.Example.Operation;
        entries["stepId"] = new DocumentText(step.Call.Id.Value);
        var plain = operation.Identifier() is { } identifier && StepGrounding.Plain(identifier);
        entries[plain ? "operationId" : "operationPath"] =
            new DocumentText(plain ? operation.Identifier()! : Path(operation, source));

        entries["x-foundry-example"] = new DocumentText(step.Call.Example.Example.Name);
        var inputs = step.Wiring.Inputs.Inputs;
        if (inputs.Count > 0)
        {
            entries["parameters"] = new DocumentSequence(inputs
                .Select<ChainedInput, IDocumentNode>(input => MappingOf("name", new DocumentText(input.Parameter.Name), "in",
                    new DocumentText(input.Parameter.Place.Code()), "value", new DocumentText("$steps."
                        + input.Output.Producer().Value + ".outputs." + input.Output.Name())))
                .ToValueList());
        }

        entries["successCriteria"] = new DocumentSequence(step.Wiring.Criteria.Conditions()
            .Select<string, IDocumentNode>(condition => MappingOf("condition", new DocumentText(condition))).ToValueList());
        var outputs = new OrderedDictionary<string, IDocumentNode>();
        foreach (var output in steps.Outputs(step.Call.Id))
        {
            outputs[output.Name()] = new DocumentText(output.Expression());
        }

        if (outputs.Count > 0)
        {
            entries["outputs"] = new DocumentMapping(outputs);
        }

        return new DocumentMapping(entries);
    }

    /// <summary><c>{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get</c>.</summary>
    private static string Path(WorkflowOperation operation, WorkflowSource source)
    {
        var key = operation.Key.Value;
        var space = key.IndexOf(' ');
        var escaped = key[(space + 1)..].Replace("~", "~0").Replace("/", "~1");
        return "{$sourceDescriptions." + source.Name + ".url}#/paths/" + escaped + "/"
            + PlainText.LowerCaseRoot(key[..Math.Max(space, 0)]);
    }

    private static DocumentMapping MappingOf(params object[] keysAndValues)
    {
        var entries = new OrderedDictionary<string, IDocumentNode>();
        for (var index = 0; index < keysAndValues.Length; index += 2)
        {
            entries[(string)keysAndValues[index]] = (IDocumentNode)keysAndValues[index + 1];
        }

        return new DocumentMapping(entries);
    }
}
