using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A reusable step pattern in the Cucumber Expressions style: <c>Claire commande un {name} taille {size}</c> (E1.3).
/// Each <c>{parameter}</c> captures the text of the field of that name; the anonymous <c>{}</c> and the types
/// <c>{int}</c>, <c>{float}</c>, <c>{word}</c> and <c>{string}</c> capture without naming a field. The whole step
/// must match.
/// </summary>
public sealed partial record StepPattern
{
    private static readonly HashSet<string> Types = ["", "int", "float", "word", "string"];

    /// <summary>The characters Java's <c>String.trim()</c> removes: every one up to U+0020.</summary>
    private static readonly char[] Trimmed = [.. Enumerable.Range(0, ' ' + 1).Select(character => (char)character)];

    /// <summary>The reason given when the expression is blank.</summary>
    public const string ExpressionBlank = "step-pattern-has-an-expression";

    public StepPattern(string expression)
    {
        Expression = PlainText.IsBlank(expression) ? throw new ArgumentException(ExpressionBlank, nameof(expression)) : expression;
    }

    public string Expression { get; }

    /// <summary>How many <c>{parameter}</c> the expression holds, typed or not.</summary>
    internal int ParameterCount() => Parameter().Count(Expression);

    /// <summary>The values a step captures by field name, if the whole step matches.</summary>
    internal IReadOnlyDictionary<string, string>? Match(string step) => Captured(new WholeText(step));

    /// <summary>
    /// The values a step captures by field name, if the whole step matches; the match is abandoned
    /// (<see cref="PatternBudgetSpentException"/>) past the budget of <see cref="BoundedText"/>.
    /// </summary>
    internal IReadOnlyDictionary<string, string>? Match(BoundedText step) => Captured(step);

    private OrderedDictionary<string, string>? Captured(IStepText step)
    {
        List<string> names = [];
        var expression = RegularExpression(names);
        var spans = StepMatcher.Matches(expression.Compiled(), expression.Groups, step);
        return spans is null ? null : Named(names, spans, step);
    }

    private static OrderedDictionary<string, string> Named(List<string> names, (int Start, int End)[] spans, IStepText step)
    {
        var captured = new OrderedDictionary<string, string>();
        Enumerable.Range(1, names.Count).Where(group => !Types.Contains(names[group - 1]))
            .ToList().ForEach(group => captured[names[group - 1]] = step.SubSequence(spans[group - 1].Start, spans[group - 1].End));
        return captured;
    }

    /// <summary>The expression as an anchored regular expression; the parameter names in order.</summary>
    private StepMatcher.Expression RegularExpression(List<string> names)
    {
        var regularExpression = new StepMatcher.Expression();
        var literal = 0;
        foreach (Match parameter in Parameter().Matches(Expression))
        {
            regularExpression.Quoted(Expression[literal..parameter.Index]);
            var name = parameter.Groups[1].Value.Trim(Trimmed);
            names.Add(name);
            regularExpression.Parameter(name);
            literal = parameter.Index + parameter.Length;
        }

        return regularExpression.Quoted(Expression[literal..]);
    }

    [GeneratedRegex("\\{([^{}]*)}")]
    private static partial Regex Parameter();
}
