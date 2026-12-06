using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The APIs a team space may bind its flows to, each with the names that bind them (E2.4, §14), indexed by rule and by
/// the key of each name, so that binding a flow costs one lookup per rule, whatever the number of APIs. Pure and
/// deterministic.
/// </summary>
public sealed class CorrespondenceTable
{
    private readonly IReadOnlyList<ApiCorrespondences> apis;
    private readonly Dictionary<BindingRule, Dictionary<string, List<ApiIdentity>>> named;

    public CorrespondenceTable(IEnumerable<ApiCorrespondences> apis)
    {
        this.apis = [.. apis];
        named = [];
        foreach (var (api, name) in this.apis.SelectMany(api => api.Correspondences.Stream().Select(name => (api.Api, name))))
        {
            Index(api, name);
        }
    }

    public IEnumerable<ApiCorrespondences> Stream() => apis;

    /// <summary>
    /// The API that flow is bound to: the rules in their order, the first that names exactly one API binding it; a rule
    /// that names two APIs or more binds nothing, and the next decides. None when no rule binds it.
    /// </summary>
    public FlowBinding? Bind(FlowName flow) =>
        Enum.GetValues<BindingRule>().Select(rule => Only(rule, flow.Key)).FirstOrDefault(binding => binding is not null);

    private void Index(ApiIdentity api, Correspondence correspondence)
    {
        var byKey = named.TryGetValue(correspondence.Rule, out var found) ? found : named[correspondence.Rule] = [];
        var apisNamed = byKey.TryGetValue(correspondence.Name.Key, out var listed) ? listed : byKey[correspondence.Name.Key] = [];
        if (!apisNamed.Contains(api))
        {
            apisNamed.Add(api);
        }
    }

    private FlowBinding? Only(BindingRule rule, string key)
    {
        var apisNamed = named.GetValueOrDefault(rule)?.GetValueOrDefault(key) ?? [];
        return apisNamed.Count == 1 ? new FlowBinding(apisNamed[0], rule) : null;
    }
}
