namespace Foundry.Domain.Design;

/// <summary>
/// The outputs of a written step, by name, each a runtime expression (<c>orderId</c> → <c>$response.body#/id</c>), and
/// the conditions of its success criteria, as written.
/// </summary>
public sealed class WrittenResults
{
    public WrittenResults(IEnumerable<KeyValuePair<string, string>> outputs, IEnumerable<string> criteria)
    {
        Outputs = new OrderedDictionary<string, string>(outputs);
        Criteria = [.. criteria];
    }

    /// <summary>The outputs, by name, in the order written.</summary>
    public IReadOnlyDictionary<string, string> Outputs { get; }

    public IReadOnlyList<string> Criteria { get; }
}
