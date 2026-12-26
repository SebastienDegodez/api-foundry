using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>The APIs with a contract the catalogue holds, as one collection: who owns each now, what tells it (A4.4), and which are private to their owner team (A5.2).</summary>
public sealed class ApiProvenances
{
    private readonly ValueList<ApiProvenance> apis;
    private readonly IReadOnlySet<ApiName> privates;

    public ApiProvenances(IEnumerable<ApiProvenance> apis, IReadOnlySet<ApiName> privates)
    {
        this.apis = new ValueList<ApiProvenance>(apis);
        this.privates = privates;
    }

    /// <summary>The API of this name; none when the catalogue does not hold it.</summary>
    public ApiProvenance? Of(ApiName api) => apis.FirstOrDefault(one => one.Api.Name == api);

    /// <summary>Those a person of these teams may be told of: one private to teams of which they are none exists for nobody else, one without owner included.</summary>
    public ApiProvenances SeenBy(IReadOnlyCollection<TeamSpaceId> teams) =>
        new(apis.Where(one => !privates.Contains(one.Api.Name) || teams.Any(one.Owner.Admits)), privates);
}
