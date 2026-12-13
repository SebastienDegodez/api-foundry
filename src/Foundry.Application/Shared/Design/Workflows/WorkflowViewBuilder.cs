using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The published view of a composed workflow and of a deduced link: the writer writes the document of each built workflow,
/// the contract tells the success code of a producer.
/// </summary>
public sealed class WorkflowViewBuilder(IGeneratedDocumentWriterGateway writer)
{
    internal ScenarioWorkflows.ScenarioWorkflowView View(ScenarioWorkflow workflow, WorkflowContract contract, string builtFrom) =>
        WorkflowViews.View(
            workflow,
            workflow.Heading.Title.Reference.Text(),
            workflow.Heading.Title.Reference.Feature,
            () => writer.Write(WorkflowDocument.Of(workflow, contract.Source).Mapping),
            builtFrom);

    internal static ScenarioWorkflows.DeducedLinkView View(DeducedLink deduced, WorkflowContract contract)
    {
        var link = deduced.Link.Link.Link;
        var producer = deduced.Link.Operation;
        // Stryker disable once Linq : a deduced link's producer is an operation of this contract (LocationLinks.Deduce matches its templates), First never misses
        return new ScenarioWorkflows.DeducedLinkView(
            producer.Value,
            contract.Operations.Operations.FirstOrDefault(operation => operation.Key.Equals(producer))?.Facts.Behaviour.Answer.Success is { } success
                ? success.Code.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : string.Empty,
            link.Target.Operation?.Value ?? string.Empty,
            link.Target.Identifier ?? string.Empty,
            link.Parameters.Select(parameter => new ScenarioWorkflows.LinkParameterView(parameter.Name, parameter.Expression)).ToValueList(),
            deduced.Calls);
    }
}
