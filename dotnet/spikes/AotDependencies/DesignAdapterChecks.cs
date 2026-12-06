using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;

namespace AotDependencies;

/// <summary>The production design adapters, natively: read a 3.0 contract, draw, write the APIExamples file, refuse a hostile contract.</summary>
internal static class DesignAdapterChecks
{
    public static Task Run(string root)
    {
        var pastry = new ContractDocument("api-pastry-2.0.yaml", Repository.Read(root, "foundry-infrastructure/src/test/resources/reference/delivery-checks/api-pastry-2.0.yaml"));
        var contract = new OpenApiContractReader().Read(pastry);
        var resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.French, new DigestDrawSource());
        var written = new YamlApiExamplesWriter().Write(contract.Api, ExampleDesigner.Standard().Design(contract, resolution).Examples);
        Assert.That(written.Contains("GET /pastry/{name}:", StringComparison.Ordinal) && written.Contains("status: \"200\"", StringComparison.Ordinal), "examples file not written: " + written);

        var hostile = new ContractDocument("F.yaml", Repository.Read(root, "foundry-infrastructure/src/test/resources/openapi/hostile/F.yaml").Replace("${server}", "http://127.0.0.1:1", StringComparison.Ordinal));
        try
        {
            new OpenApiContractReader().Read(hostile);
            throw new InvalidOperationException("a hostile contract was read");
        }
        catch (ContractNotSupportedException)
        {
            // Refused, as expected.
        }

        // The workflow readers of EP-014-S03: Gherkin scenarios, an Arazzo document and what a contract offers a workflow.
        var scenarios = new GherkinScenarioReader().Read(new FeatureDocument("flow-binding.feature", Repository.Read(root, "dotnet/tests/Foundry.UnitTest/FlowBindings/flow-binding.feature")));
        Assert.That(scenarios.Count > 1, "scenarios not read");
        var arazzo = new YamlArazzoReader().Read(new ArazzoDocument("payer-une-commande.arazzo.yaml", Repository.Read(root, "foundry-infrastructure/src/test/resources/reference/arazzo-order-flow/payer-une-commande.arazzo.yaml")));
        Assert.That(arazzo.Workflows.Count == 1 && arazzo.Workflows[0].Steps.Count == 4, "arazzo not read");
        var workflow = new OpenApiWorkflowContracts().Read(new ContractDocument("order-api-1.3.yaml", Repository.Read(root, "foundry-infrastructure/src/test/resources/reference/arazzo-order-flow/order-api-1.3.yaml")));
        Assert.That(workflow.Operations.Operations.Count == 4 && workflow.Source.Name == "order-api", "workflow contract not read");

        Assert.That(new OpenApiServerHosts().HostsOf(new ContractDocument("s.yaml", "servers: [{url: 'https://Api.Local:8443/v1'}]\npaths: {}\n")).SequenceEqual(["api.local"]), "host not read");
        return Task.CompletedTask;
    }
}
