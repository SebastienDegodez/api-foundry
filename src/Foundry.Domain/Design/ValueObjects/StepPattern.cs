using System.Text;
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

    /// <summary>The expression as a regular expression, compiled once, at its first match.</summary>
    private readonly Lazy<CompiledStep> compiled;

    public StepPattern(string expression)
    {
        Expression = PlainText.IsBlank(expression) ? throw new ArgumentException(ExpressionBlank, nameof(expression)) : expression;
        compiled = new Lazy<CompiledStep>(() => CompiledStep.Of(Expression));
    }

    public string Expression { get; }

    /// <summary>How many <c>{parameter}</c> the expression holds, typed or not.</summary>
    internal int ParameterCount() => Parameter().Count(Expression);

    /// <summary>The values a step captures by field name, if the whole step matches; none when the match is abandoned.</summary>
    internal IReadOnlyDictionary<string, string>? Match(string step) => Attempt(step).Captured;

    /// <summary>
    /// The values a step captures by field name, if the whole step matches; the match is abandoned past
    /// <see cref="UserPattern.MatchTimeout"/>, which a step expression, read without backtracking, never reaches in practice.
    /// </summary>
    internal (IReadOnlyDictionary<string, string>? Captured, bool Abandoned) Attempt(string step)
    {
        try
        {
            return (compiled.Value.Captured(step), false);
        }
        catch (RegexMatchTimeoutException)
        {
            return (null, true);
        }
    }

    public bool Equals(StepPattern? other) => other is not null && Expression == other.Expression;

    public override int GetHashCode() => Expression.GetHashCode(StringComparison.Ordinal);

    /// <summary>
    /// The expression as an anchored .NET regular expression, read without backtracking: its literal text escaped, each
    /// parameter a group (<c>(.*)</c>, <c>(-?[0-9]+)</c>, <c>(-?[0-9]*\.?[0-9]+)</c>, <c>(\S+)</c>, <c>"([^"]*)"</c>, else
    /// <c>(.+?)</c>), and the parameter names in group order.
    /// </summary>
    private sealed class CompiledStep(Regex regex, IReadOnlyList<string> names)
    {
        internal static CompiledStep Of(string expression)
        {
            var written = new StringBuilder(@"\A");
            var names = new List<string>();
            var literal = 0;
            foreach (Match parameter in Parameter().Matches(expression))
            {
                written.Append(Regex.Escape(expression[literal..parameter.Index]));
                var name = parameter.Groups[1].Value.Trim(Trimmed);
                names.Add(name);
                written.Append(Group(name));
                literal = parameter.Index + parameter.Length;
            }

            written.Append(Regex.Escape(expression[literal..])).Append(@"\z");
            return new CompiledStep(
                new Regex(written.ToString(), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, UserPattern.MatchTimeout),
                names);
        }

        internal OrderedDictionary<string, string>? Captured(string step)
        {
            var match = regex.Match(step);
            if (!match.Success)
            {
                return null;
            }

            var captured = new OrderedDictionary<string, string>();
            Enumerable.Range(1, names.Count).Where(group => !Types.Contains(names[group - 1]))
                .ToList().ForEach(group => captured[names[group - 1]] = match.Groups[group].Value);
            return captured;
        }

        private static string Group(string type) => type switch
        {
            "" => "(.*)",
            "int" => "(-?[0-9]+)",
            "float" => @"(-?[0-9]*\.?[0-9]+)",
            "word" => @"(\S+)",
            "string" => "\"([^\"]*)\"",
            _ => "(.+?)",
        };
    }

    [GeneratedRegex("\\{([^{}]*)}")]
    private static partial Regex Parameter();
}
