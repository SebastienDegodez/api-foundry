using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The path of an operation as the contract writes it (<c>/payments/{paymentId}/refunds</c>), whose parameters a person
/// types in order, without naming them (FR-501).
/// </summary>
internal sealed record CallablePath(string Template)
{
    /// <summary>The path with these values in place, each escaped as a segment; as many values as parameters, none empty.</summary>
    internal string Filled(ValueList<string> values)
    {
        var parameters = Parameters();
        if (values.Count < parameters.Count)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.Missing, string.Join(", ", parameters.Skip(values.Count).Select(name => "<" + name + ">")));
        }
        if (values.Count > parameters.Count)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.Unexpected, values[parameters.Count]);
        }
        return parameters.Zip(values).Aggregate(Template, (path, given) => path.Replace("{" + given.First + "}", Segment(given.First, given.Second), StringComparison.Ordinal));
    }

    /// <summary>The parameters of the path, in order: every call gives each of them.</summary>
    internal ValueList<OperationArgument> Arguments() =>
        [.. Parameters().Select(name => new OperationArgument(new CallableSpot(CallPlace.Path, name), true))];

    /// <summary>The value escaped: it holds no brace, so it never reads as another parameter.</summary>
    private static string Segment(string parameter, string value) =>
        value.Length == 0 ? throw new CallArgumentRefusedException(CallArgumentFlaw.Missing, "<" + parameter + ">") : Uri.EscapeDataString(value);

    /// <summary>The names between braces, in the order of the path, each once.</summary>
    private List<string> Parameters() =>
        [.. Template.Split('{').Skip(1).Where(part => part.Contains('}', StringComparison.Ordinal)).Select(part => part[..part.IndexOf('}', StringComparison.Ordinal)]).Distinct(StringComparer.Ordinal)];
}
