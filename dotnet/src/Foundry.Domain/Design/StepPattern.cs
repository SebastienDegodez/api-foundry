using System.Text;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// A reusable step pattern in the Cucumber Expressions style: <c>Claire commande un {name} taille {size}</c> (E1.3).
/// Each <c>{parameter}</c> captures the text of the field of that name; the anonymous <c>{}</c> and the types
/// <c>{int}</c>, <c>{float}</c>, <c>{word}</c> and <c>{string}</c> capture without naming a field. The whole step
/// must match.
/// </summary>
public sealed partial record StepPattern
{
    // Java's `.`, `\d` and `\S` are ASCII and line-terminator aware where .NET's are Unicode: spelled out to match.
    private const string Line = "[^\\n\\r\\u0085\\u2028\\u2029]";
    private const string Any = "(" + Line + "+?)";

    private static readonly Dictionary<string, string> Types = new()
    {
        [""] = "(" + Line + "*)",
        ["int"] = "(-?[0-9]+)",
        ["float"] = "(-?[0-9]*\\.?[0-9]+)",
        ["word"] = "([^ \\t\\n\\x0B\\f\\r]+)",
        ["string"] = "\"([^\"]*)\"",
    };

    /// <summary>The reason given when the expression is blank.</summary>
    public const string ExpressionBlank = "step-pattern-has-an-expression";

    public StepPattern(string expression)
    {
        Expression = string.IsNullOrWhiteSpace(expression) ? throw new ArgumentException(ExpressionBlank, nameof(expression)) : expression;
    }

    public string Expression { get; }

    /// <summary>How many <c>{parameter}</c> the expression holds, typed or not.</summary>
    internal int ParameterCount() => Parameter().Count(Expression);

    /// <summary>The values a step captures by field name, if the whole step matches.</summary>
    internal IReadOnlyDictionary<string, string>? Match(string step) => Captured(step, Regex.InfiniteMatchTimeout);

    /// <summary>
    /// The values a step captures by field name, if the whole step matches; the match is abandoned
    /// (<see cref="PatternBudgetSpentException"/>) past the budget of <see cref="BoundedText"/>.
    /// </summary>
    internal IReadOnlyDictionary<string, string>? Match(BoundedText step)
    {
        try
        {
            return Captured(step.ToString(), BoundedText.Timeout);
        }
        catch (RegexMatchTimeoutException)
        {
            throw new PatternBudgetSpentException();
        }
    }

    private OrderedDictionary<string, string>? Captured(string step, TimeSpan timeout)
    {
        List<string> names = [];
        var matcher = new Regex(RegularExpression(names), RegexOptions.CultureInvariant, timeout).Match(step);
        return matcher.Success ? Named(names, matcher) : null;
    }

    private static OrderedDictionary<string, string> Named(List<string> names, Match matcher)
    {
        var captured = new OrderedDictionary<string, string>();
        Enumerable.Range(1, names.Count).Where(group => !Types.ContainsKey(names[group - 1]))
            .ToList().ForEach(group => captured[names[group - 1]] = matcher.Groups[group].Value);
        return captured;
    }

    /// <summary>The expression as an anchored regular expression; the parameter names in order.</summary>
    private string RegularExpression(List<string> names)
    {
        var regularExpression = new StringBuilder("^");
        var literal = 0;
        foreach (Match parameter in Parameter().Matches(Expression))
        {
            regularExpression.Append(Regex.Escape(Expression[literal..parameter.Index]));
            var name = parameter.Groups[1].Value.Trim();
            names.Add(name);
            regularExpression.Append(Types.GetValueOrDefault(name, Any));
            literal = parameter.Index + parameter.Length;
        }
        return regularExpression.Append(Regex.Escape(Expression[literal..])).Append("\\z").ToString();
    }

    [GeneratedRegex("\\{([^{}]*)}")]
    private static partial Regex Parameter();
}
