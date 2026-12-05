using Gherkin;

namespace AotDependencies;

internal static class GherkinChecks
{
    public static Task Parse(string root)
    {
        var text = Repository.Read(root, "foundry-application/src/test/resources/feature/flow-binding/flow-binding.feature");
        var document = new Parser().Parse(new StringReader(text));
        var feature = document.Feature ?? throw new InvalidOperationException("no feature");
        var scenarios = feature.Children.OfType<Gherkin.Ast.Scenario>().Count();
        Assert.That(scenarios > 1, "scenarios not read");
        Assert.That(feature.Language == "en" || feature.Language == "fr", "language " + feature.Language);
        return Task.CompletedTask;
    }
}
