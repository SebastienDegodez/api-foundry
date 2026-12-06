namespace Foundry.Domain.Design;

/// <summary>
/// What a written step sends and expects: each parameter's value as written, by name (<c>orderId</c> →
/// <c>$steps.createOrder.outputs.orderId</c>), and its outputs and success criteria.
/// </summary>
public sealed class WrittenExchange
{
    public WrittenExchange(IEnumerable<KeyValuePair<string, string>> parameters, WrittenResults results)
    {
        Parameters = new OrderedDictionary<string, string>(parameters);
        Results = results;
    }

    /// <summary>The parameters, by name, in the order written.</summary>
    public IReadOnlyDictionary<string, string> Parameters { get; }

    public WrittenResults Results { get; }
}
