namespace Foundry.Domain.Design;

/// <summary>
/// Designs the examples of a contract with an ordered list of techniques (E1.2): for each operation in contract
/// order, each technique in list order adds its examples, its coverage gaps and its notices, except an example asking
/// for a stream the operation does not describe (E1.4); such an operation is reported <c>StreamingNotDescribed</c>.
/// Each technique stops at its bound (<see cref="ExampleBudget"/>), reported <c>too-many-examples</c> on each operation it leaves
/// out. Pure and deterministic.
/// </summary>
public sealed class ExampleDesigner
{
    private readonly IReadOnlyList<IExampleTechnique> techniques;

    public ExampleDesigner(IReadOnlyList<IExampleTechnique> techniques)
    {
        this.techniques = [.. techniques];
    }

    /// <summary>
    /// The techniques run when none is selected: <c>nominal</c>, then the declared errors and their negatives
    /// (stories #23 and #10).
    /// </summary>
    public static ExampleDesigner Standard() => new([new NominalExampleDesigner(), new DeclaredErrorDesigner()]);

    /// <summary>
    /// What its techniques design for the contract, each value resolved with <paramref name="resolution"/> (E1.8), each
    /// example of an operation with its own path parameters (PRD §5), less the examples asking for a stream the
    /// operation does not describe (E1.4).
    /// </summary>
    public ExampleDesign Design(IExampleContract contract, ValueResolution resolution)
    {
        ValueResolution design = resolution.Renewed();
        IReadOnlyList<BoundedTechnique> bounded = [.. techniques.Select(technique => new BoundedTechnique(technique, design.Within(BudgetOf(technique, contract))))];
        return contract.Design(operation => operation.WithoutUndescribedStream(ExampleDesign.Joined(bounded.Select(technique => technique.Design(operation)))));
    }

    private ExampleBudget BudgetOf(IExampleTechnique technique, IExampleContract contract) =>
        contract.Kind == ContractKind.GraphQl && technique.Label.Technique == Technique.Nominal
            ? ExampleBudget.OfEveryOperation()
            : ExampleBudget.OfOneTechniqueAmong(techniques.Count);
}
