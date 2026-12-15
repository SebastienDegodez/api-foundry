using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// What <c>foundry audit</c> prints (E1.9): a heading naming the API and the ruleset, one line per finding with its level,
/// rule and places, then the count. The words come from the command line's message files in the person's language
/// (E1.21).
/// </summary>
internal sealed class AuditConsoleReport(MessageBundle messages) : IConsoleAuditReportGateway
{
    /// <summary>The lines of the report, one per entry.</summary>
    public IReadOnlyList<string> Lines(ContractAudit audit)
    {
        var findings = audit.Report.Findings;
        var wording = new MessageRuleWording(messages);
        return
        [
            messages.Text("audit.heading", audit.Contract.Api.DisplayName(), audit.Report.Ruleset.Text()),
            .. findings.Values.Select(finding => Line(finding, wording)),
            messages.Text("audit.summary", findings.Values.Count, findings.Errors(), findings.Warnings()),
        ];
    }

    private string Line(Finding finding, MessageRuleWording wording)
    {
        var rule = finding.Citation.Rule.Identity;
        return messages.Text(
            "audit.finding",
            messages.Text("audit.level." + finding.Level.Identifier),
            rule.Text(),
            string.Join(", ", finding.Observation.Locations.Values.Select(location => location.Site.Name + ":" + location.Line.Number)),
            wording.Message(rule, finding.Observation.Arguments.Values));
    }
}
