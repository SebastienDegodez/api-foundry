using System.Collections.Concurrent;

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
        /// <summary>The values once read: the choices of a rule ask the same one, as many times as an enumeration has values.</summary>
        private readonly ConcurrentDictionary<IDispatchValue, string?> read = new();

        public bool OneOf(OneOfCondition condition) => condition.Known.Holds(Read(condition.Value));

        public bool Missing(MissingCondition condition) => Read(condition.Value) is null;

        public bool All(AllCondition condition) => condition.Conditions.All(each => each.Accept(this));

        private string? Read(IDispatchValue value) => read.GetOrAdd(value, asked => asked.Accept(request));
    }
}
