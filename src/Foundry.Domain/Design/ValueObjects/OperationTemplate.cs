using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// An operation of the contract as a template a concrete call matches: same method, as many path segments, each literal
/// segment equal, each parameter segment (<c>{name}</c>) not empty (E2.3).
/// </summary>
public sealed partial record OperationTemplate(OperationKey Operation)
{
    private const char Separator = '/';

    /// <summary>The match of the call, with its path values; none when it does not match.</summary>
    internal OperationMatch? Match(CallTarget call)
    {
        string[] template = Segments(Path());
        string[] concrete = Segments(call.Path);
        string method = PlainText.UpperCaseRoot(call.Method);
        bool matches = Method() == method && template.Length == concrete.Length
            && Enumerable.Range(0, template.Length).All(index => Fits(template[index], concrete[index]));
        return matches ? new OperationMatch(Operation, Values(template, concrete)) : null;
    }

    /// <summary>Whether its path holds no parameter.</summary>
    internal bool Exact() => !Parameter().IsMatch(Path());

    private static PathValues Values(string[] template, string[] concrete)
    {
        var values = new OrderedDictionary<string, string>();
        foreach (int index in Enumerable.Range(0, template.Length).Where(index => WholeParameter().IsMatch(template[index])))
        {
            values[Name(template[index])] = PercentDecoding.Segment(concrete[index]);
        }

        return new PathValues(values);
    }

    private static bool Fits(string template, string concrete) =>
        template == concrete || (WholeParameter().IsMatch(template) && concrete.Length != 0);

    private static string Name(string segment) => segment[1..^1];

    private static string[] Segments(string path) => path.Split(Separator);

    private string Method() => Operation.Value[..Operation.Value.IndexOf(' ', StringComparison.Ordinal)];

    private string Path() => Operation.Value[(Operation.Value.IndexOf(' ', StringComparison.Ordinal) + 1)..];

    [GeneratedRegex("\\{([^}/]+)}", RegexOptions.CultureInvariant)]
    private static partial Regex Parameter();

    /// <summary>Java <c>matches()</c> of the same expression: the whole segment.</summary>
    [GeneratedRegex("^\\{([^}/]+)}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex WholeParameter();
}
