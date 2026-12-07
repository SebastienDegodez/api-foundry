using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The links a team space declares in its dictionary (E3.4), asked of Team context, as links of origin <c>dictionary</c>
/// between operations the contract holds; an entry whose operation or target the contract does not hold links nothing.
/// </summary>
internal sealed class TeamDeclaredLinks(RetrieveTeamLinksUseCase links)
{
    internal ProducerLinks Of(TeamSpaceId teamSpaceId, WorkflowContract contract) =>
        Of(links.Retrieve(new RetrieveTeamLinksQuery(teamSpaceId)), contract);

    internal static ProducerLinks Of(TeamLinks declared, WorkflowContract contract)
    {
        var held = contract.Operations.Operations.Select(operation => operation.Key).ToList();
        return new ProducerLinks(
            declared.Links.Select(Declared)
                .Where(link => held.Contains(link.Operation) && link.Link.Link.Target.Operation is { } target && held.Contains(target))
                .ToValueList());
    }

    private static ProducerLink Declared(TeamLinks.TeamLinkView link) =>
        new(
            new OperationKey(link.Operation),
            new TracedLink(
                new ContractLink(
                    new LinkTarget(null, new OperationKey(link.Target)),
                    link.Parameters.Select(parameter => new LinkParameter(parameter.Name, parameter.Expression)).ToValueList()),
                LinkSource.Dictionary));
}
