using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// What a member sees of the audits of a team space: the ruleset that produced them, the rules disabled in it, each
/// audited contract with its counts, their findings by type, the sources that did not answer and the contracts left out (E1.9, E1.18).
/// </summary>
public sealed record AuditOverviewViewModel(
    string Ruleset,
    IReadOnlyList<string> DisabledRules,
    IReadOnlyList<AuditSummaryViewModel> Contracts,
    IReadOnlyList<TypeTallyViewModel> Types,
    IReadOnlyList<string> Unreached,
    IReadOnlyList<string> Unreadable)
{
    /// <summary>The overview of these audits, as seen by a team space: the ruleset of the latest one.</summary>
    internal static AuditOverviewViewModel Of(
        IReadOnlyList<ContractAudited> audits,
        IReadOnlyList<string> unreached,
        IReadOnlyList<string> unreadable,
        PrimarySource primary)
    {
        var latest = audits.MaxBy(audited => audited.AuditedAt)?.Audit.Report.Ruleset;
        return new AuditOverviewViewModel(
            latest?.Text() ?? string.Empty,
            [.. latest?.Disabled.Values.Select(rule => rule.Text()) ?? []],
            Summaries(audits, primary),
            TypeTallyViewModel.Of(Findings.OfAll(audits.Select(audited => audited.Audit.Report.Findings))),
            unreached,
            unreadable);
    }

    private static List<AuditSummaryViewModel> Summaries(IReadOnlyList<ContractAudited> audits, PrimarySource primary)
    {
        var roles = SourceRoles.Of(audits, primary);
        return [.. audits.Select(audited => AuditSummaryViewModel.Of(audited, roles.Of(audited)))];
    }
}

/// <summary>One audited contract of a team space: its key, API, source, ruleset, counts, in all and by type, and the moment it was audited.</summary>
public sealed record AuditSummaryViewModel(
    string Key,
    string ApiName,
    string ApiVersion,
    string Source,
    string Artifact,
    string Ruleset,
    long Errors,
    long Warnings,
    IReadOnlyList<TypeTallyViewModel> Types,
    DateTimeOffset AuditedAt,
    string Role)
{
    internal static AuditSummaryViewModel Of(ContractAudited audited, string role)
    {
        var findings = audited.Audit.Report.Findings;
        var contract = audited.Audit.Contract;
        return new AuditSummaryViewModel(
            audited.Key(),
            contract.Api.Name.Value,
            contract.Api.Version.Value,
            contract.Origin.Source.Identifier,
            contract.Origin.Artifact,
            audited.Audit.Report.Ruleset.Text(),
            findings.Errors(),
            findings.Warnings(),
            TypeTallyViewModel.Of(findings),
            audited.AuditedAt,
            role);
    }
}

/// <summary>The errors and warnings of one type, in one audited contract or in all of them.</summary>
public sealed record TypeTallyViewModel(string Type, long Errors, long Warnings)
{
    internal static IReadOnlyList<TypeTallyViewModel> Of(Findings findings) =>
        [.. findings.ByType().Select(tally => new TypeTallyViewModel(tally.Type.Identifier, tally.Findings.Errors(), tally.Findings.Warnings()))];
}
