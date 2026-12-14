using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractLinks"/> (E3.7, E1.15): one link addition per link, applied to the contract's text
/// by the <see cref="IContractEditor"/>, every other line kept byte for byte; its description says how many observed
/// <c>Location</c> headers it is deduced from. A contract the editor cannot read refuses every link. Writes nothing,
/// records nothing.
/// </summary>
public sealed class ContractLinkAnswers(IContractEditor editor) : IContractLinks
{
    public ValueTask<ContractLinksProposal> ProposeAsync(ProposeContractLinksQuery query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Proposed(query));
    }

    private ContractLinksProposal Proposed(ProposeContractLinksQuery query)
    {
        var additions = query.Links.Select(Addition).Cast<IContractEdit>().ToList();
        try
        {
            var edited = editor.Edit(query.Contract, additions);
            return new ContractLinksProposal(
                edited.Revised,
                Enumerable.Range(0, additions.Count).Where(index => edited.Refused.Contains(additions[index])).Select(index => query.Links[index]).ToValueList());
        }
        catch (ContractNotReadableException)
        {
            return new ContractLinksProposal(query.Contract, query.Links);
        }
    }

    private static LinkAddition Addition(ProposedLinkView link)
    {
        var parameters = new OrderedDictionary<string, string>();
        foreach (var parameter in link.Parameters)
        {
            parameters[parameter.Name] = parameter.Expression;
        }

        return new LinkAddition(
            new LinkSite(new OperationKey(link.Operation), link.Status),
            new AddedLink(
                new LinkHeading(link.Name, "Deduced by Foundry from " + link.Calls.ToString(System.Globalization.CultureInfo.InvariantCulture) + " observed Location headers"),
                new LinkCall(link.TargetId, parameters)));
    }
}
