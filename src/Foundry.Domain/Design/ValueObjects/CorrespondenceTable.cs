using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The APIs a team space may bind its flows to, each with what binds them (E2.4, §14), indexed by correspondence, so that
/// binding a flow costs a few lookups, whatever the number of APIs. Pure and deterministic.
/// </summary>
public sealed class CorrespondenceTable
{
    private static readonly IReadOnlyList<BindingRule> InOrder = Enum.GetValues<BindingRule>();
    private static readonly IReadOnlyList<BindingRule> Declared = [BindingRule.MicrocksLabel, BindingRule.TeamMapping];

    private readonly IReadOnlyList<ApiCorrespondences> apis;
    private readonly Dictionary<Correspondence, List<ApiIdentity>> named;

    public CorrespondenceTable(IEnumerable<ApiCorrespondences> apis)
    {
        this.apis = [.. apis];
        var shared = SharedNames();
        named = this.apis
            .SelectMany(api => api.Correspondences.Stream().Select(correspondence => (api.Api, Correspondence: correspondence)))
            .Where(pair => !shared.Contains(pair.Correspondence))
            .GroupBy(pair => pair.Correspondence, pair => pair.Api)
            .ToDictionary(found => found.Key, found => found.ToList());
    }

    public IEnumerable<ApiCorrespondences> Stream() => apis;

    /// <summary>
    /// The API that flow is bound to: the rules in their order, the first that names exactly one API binding it; a rule
    /// that names two APIs or more binds nothing, and the next decides; a name counts for every API that has it, also one
    /// its labels narrow and that the name alone never binds. When a label asks for the host or the version of
    /// the flow, the names of the APIs no longer count: its labels name one API, or a line of the team decides. None when
    /// no rule binds it.
    /// </summary>
    public FlowBinding? Bind(FlowIdentity flow)
    {
        IReadOnlyList<FlowIdentity> declarable = [.. flow.Declarable()];
        return RulesOf(declarable).Select(rule => Only(rule, declarable)).FirstOrDefault(binding => binding is not null);
    }

    /// <summary>The names several APIs have, two versions of one API: they bind nothing, whatever the labels of one ask for.</summary>
    private HashSet<Correspondence> SharedNames() =>
        apis.GroupBy(api => new Correspondence(BindingRule.ServiceName, new FlowName(api.Api.Name.Value)))
            .Where(sameName => sameName.Count() > 1)
            .Select(sameName => sameName.Key)
            .ToHashSet();

    private IReadOnlyList<BindingRule> RulesOf(IReadOnlyList<FlowIdentity> declarable) =>
        declarable.Any(identity => identity.Narrows() && named.ContainsKey(new Correspondence(BindingRule.MicrocksLabel, identity)))
            ? Declared
            : InOrder;

    private FlowBinding? Only(BindingRule rule, IReadOnlyList<FlowIdentity> declarable)
    {
        IReadOnlyList<ApiIdentity> matching =
            [.. declarable.SelectMany(identity => named.GetValueOrDefault(new Correspondence(rule, identity)) ?? []).Distinct()];
        return matching.Count == 1 ? new FlowBinding(matching[0], rule) : null;
    }
}
