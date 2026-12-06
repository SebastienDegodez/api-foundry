using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The query parameters the matched calls carried and their operations do not declare, by operation and name in the
/// order they first appeared, each with the calls that carried it; at most <see cref="Rows"/>, the uses of the others
/// counted. A name that carries a credential, or that <see cref="ObservedName"/> does not list (not plain, longer than 64
/// characters, shaped like a secret or reading as a value), is never kept: it is counted withheld (§11 Données). A name in
/// brackets, as a deep object or an array writes it (<c>filter[status]</c>, <c>ids[]</c>), is declared when the operation
/// declares it as written or the name before its brackets; otherwise it is listed once by that name (<c>filter</c>,
/// <c>ids</c>).
/// </summary>
internal sealed class ParameterTally
{
    internal const int Rows = 100;

    private readonly OrderedDictionary<ParameterKey, int> counts = [];
    private readonly HiddenParameters hidden;

    internal ParameterTally(HiddenParameters hidden)
    {
        this.hidden = hidden;
    }

    internal void Add(OperationKey operation, ParameterSpecifications declared, QueryNames names, CoverageOmissions omissions)
    {
        omissions.Add(CoverageOmission.QueryName, names.Unread);
        foreach (string name in names.Names.Where(name => declared.Schema(name) is null).Select(QueryNames.Parameter)
                     .Where(name => declared.Schema(name) is null).Distinct())
        {
            Count(new ParameterKey(operation, name), omissions);
        }
    }

    /// <summary>Each parameter kept, with the calls of its operation.</summary>
    internal IReadOnlyList<UndocumentedParameter> Parameters(IReadOnlyDictionary<OperationKey, int> calls) =>
        [.. counts.Select(entry => new UndocumentedParameter(entry.Key, new Presence(entry.Value, calls[entry.Key.Operation])))];

    private void Count(ParameterKey key, CoverageOmissions omissions)
    {
        if (Withheld(key.Name))
        {
            omissions.Add(CoverageOmission.WithheldParameter, 1);
            return;
        }

        if (counts.ContainsKey(key) || counts.Count < Rows)
        {
            counts[key] = counts.GetValueOrDefault(key) + 1;
            return;
        }

        omissions.Add(CoverageOmission.Parameter, 1);
    }

    private bool Withheld(string name) => hidden.Hides(name) || !ObservedName.Listable(name);
}
