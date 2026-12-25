using Foundry.Application.ContractAudits.Published;
using System.Globalization;
using System.Text;
using Foundry.Application.Shared;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Audits the contracts of a team space, for a user who may change it (<see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>,
/// A2.2: its audits are replaced for everyone): each contract Test design finds for it whose API the team may change, its own or
/// a common one (API ownership rule: the audit of another team's API is that team's alone, §11 Isolation), outlined then
/// audited by the team's ruleset (E1.18), its <see cref="ContractAudited"/> recorded at the same time for all; answers the
/// team space's audits (E1.9). A contract that cannot be read or audited is left out, logged with its key and listed as
/// unreadable in the answer; the others are audited.
/// </summary>
public sealed class AuditContractsUseCase(
    IAuditContractsSources sources,
    TimeProvider clock,
    IContractAuditsGateway audits,
    IContractAuditLog log,
    IUserAuthorization user)
{
    public async Task<AuditOverviewViewModel> AuditAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireChange(teamSpaceId);
        var ruleset = (await sources.RuleChoicesOfAsync(teamSpaceId, cancellationToken)).RulesetOf(teamSpaceId);
        var contracts = await sources.ContractsOfAsync(teamSpaceId, cancellationToken);
        var now = clock.GetUtcNow();
        var unreadable = new List<string>();
        var audited = contracts.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .SelectMany(contract => Audited(contract, ruleset, now, unreadable).Where(audit => contracts.Admit(teamSpaceId, contract, audit.Audit.Contract.Api.Name)))
            .ToList();
        foreach (var source in Answered(contracts))
        {
            // The audits of each source replace its own: a stop of the host is checked before each replace, which then waits as
            // long as the store may for its lock, so that neither the stop nor the other replace cuts it half way.
            using var budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
            await audits.ReplaceAsync(
                teamSpaceId, source, source == SourceKind.Git ? contracts.Repository : null, [.. audited.Where(audit => audit.Source() == source)], budget.Token);
        }
        return await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(sources), teamSpaceId, contracts.Unreached, unreadable, cancellationToken);
    }

    /// <summary>The sources that answered: their audits replace the previous ones; a source that did not answer keeps its last audits.</summary>
    private static IEnumerable<SourceKind> Answered(AuditableContracts contracts) =>
        new[] { SourceKind.Microcks, SourceKind.Git }.Where(source => !contracts.Unreached.Contains(source.Identifier));

    /// <summary>
    /// One contract that cannot be audited, whatever the reason, its origin included, is left out: it never stops the audit
    /// of the others, and it never vanishes silently. The log names its key and why, never what the parser quoted of its
    /// content.
    /// </summary>
    private IEnumerable<ContractAudited> Audited(AuditableContract contract, Ruleset ruleset, DateTimeOffset now, List<string> unreadable)
    {
        var key = contract.Source + ":" + contract.Artifact;
        try
        {
            var origin = new ContractOrigin(SourceKind.Named(contract.Source), contract.Artifact);
            var outline = sources.Outline(contract.Content);
            return [new ContractAudited(new ContractAudit(new AuditedContract(outline.Api, origin), ruleset.Audit(outline)), now)];
        }
#pragma warning disable CA1031 // One contract that fails, whatever the reason, never stops the audit of the others.
        catch (Exception failed)
#pragma warning restore CA1031
        {
            log.LeftOut(Printable(key), Why(failed));
            unreadable.Add(key);
            return [];
        }
    }

    /// <summary>A key with its line breaks and other control characters escaped: a contract's name never forges a log line.</summary>
    private static string Printable(string key) =>
        string.Concat(key.EnumerateRunes().Select(rune => Rune.IsControl(rune) ? "\\u" + rune.Value.ToString("x4", CultureInfo.InvariantCulture) : rune.ToString()));

    /// <summary>The reason code of a refused contract (<c>DUPLICATE_KEY</c>), the failure's type otherwise.</summary>
    private static string Why(Exception failed) =>
        failed is ContractNotReadableException refused ? refused.Reason.Code() : failed.GetType().Name;
}
