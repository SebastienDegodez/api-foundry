namespace Foundry.Application.Traffic;

/// <summary>
/// A source of the team space's contracts did not answer (Microcks, the team's repository), so the hosts in the scope of
/// a HAR import are not known (E2.17, §11 Innocuité): the import is refused, nothing kept, rather than ignore calls a
/// contract of that source would have taken.
/// </summary>
public sealed class ContractSourcesUnreachableException(IEnumerable<string> sources) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractSourcesUnreachable";

    public IReadOnlyList<string> Sources { get; } = [.. sources];
}
