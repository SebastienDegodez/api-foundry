namespace Foundry.Domain.Design;

/// <summary>
/// Plays a dispatch rule on a request, as the mock would (#626 AC-05): the example of the first choice whose condition
/// holds, else the fallback. Evaluates the rule's own tree: no script is run.
/// </summary>
public static class DispatchEvaluator
{
    public static ExampleName Reached(DispatchRule rule, IDispatchValueVisitor<string?> request)
    {
        var holds = new Holds(request);
        return rule.Choices.FirstOrDefault(choice => choice.Condition.Accept(holds))?.Example ?? rule.Otherwise;
    }

    private sealed class Holds(IDispatchValueVisitor<string?> request) : IDispatchConditionVisitor<bool>
    {
        public bool OneOf(OneOfCondition condition) => condition.Known.Holds(condition.Value.Accept(request));

        public bool Missing(MissingCondition condition) => condition.Value.Accept(request) is null;

        public bool All(AllCondition condition) => condition.Conditions.All(each => each.Accept(this));
    }
}
