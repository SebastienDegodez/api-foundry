using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.AlgorithmListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ListAlgorithmsQuery"/>: the nine algorithms Foundry brings, then those the catalogue loaded when
/// Foundry started adds, each on unless the team space's own configuration switched its identifier off (E1.12, §11
/// Isolation). Only the algorithms of the techniques a person selects can be switched off; the others are always on, and a
/// name that switches nothing off is reported, not ignored. It changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListAlgorithmsUseCase(AlgorithmCatalog catalog, IDisabledAlgorithms disabled, IUserAuthorization user)
{
    public async Task<AlgorithmListViewModel> HandleAsync(ListAlgorithmsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var off = await disabled.OfAsync(query.TeamSpaceId, cancellationToken);
        var builtIn = BuiltInAlgorithms.References();
        List<AlgorithmReference> references = [.. builtIn, .. catalog.Algorithms().Where(reference => !builtIn.Contains(reference))];
        return new AlgorithmListViewModel(
            new ValueList<AlgorithmRow>(references.Select(reference => Row(reference, off))),
            new ValueList<IgnoredSwitch>(off.Names.SelectMany(name => Ignored(name, references))));
    }

    private static AlgorithmRow Row(AlgorithmReference reference, DisabledAlgorithms off) =>
        new(reference.Id, reference.Version, StateOf(reference, off));

    private static AlgorithmState StateOf(AlgorithmReference reference, DisabledAlgorithms off)
    {
        if (!Technique.SwitchableAlgorithms().Contains(reference))
        {
            return AlgorithmState.AlwaysOn;
        }

        return off.Disables(reference) ? AlgorithmState.Off : AlgorithmState.On;
    }

    private static IEnumerable<IgnoredSwitch> Ignored(AlgorithmName name, List<AlgorithmReference> references)
    {
        var named = references.Where(name.Names).ToList();
        if (named.Count == 0)
        {
            return [new IgnoredSwitch(name.Value, IgnoredReason.Unknown)];
        }

        var switchable = named.Any(Technique.SwitchableAlgorithms().Contains);
        return switchable ? [] : [new IgnoredSwitch(name.Value, IgnoredReason.AlwaysOn)];
    }
}
