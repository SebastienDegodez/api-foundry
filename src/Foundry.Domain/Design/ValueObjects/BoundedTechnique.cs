namespace Foundry.Domain.Design;

/// <summary>A technique as one generation runs it: with the values of the generation, within its own <see cref="ExampleBudget"/>.</summary>
internal sealed record BoundedTechnique(IExampleTechnique Technique, ValueResolution Resolution)
{
    /// <summary>What the technique designs for the operation; an operation it stops at, or no longer reaches, is reported <c>too-many-examples</c>.</summary>
    internal ExampleDesign Design(ContractOperation operation)
    {
        if (Resolution.Budget().IsSpent())
        {
            return LeftOut(operation);
        }

        ExampleDesign designed = Technique.Design(operation, Resolution);
        Resolution.Budget().Spend(designed.Gaps());
        return Resolution.Budget().HasRefused() ? designed.Plus(LeftOut(operation)) : designed;
    }

    private ExampleDesign LeftOut(ContractOperation operation) =>
        new(new ExampleSet([]), [new CoverageGap(operation.Operation, string.Empty, Technique.Label, GapReason.TooManyExamples)], []);
}
