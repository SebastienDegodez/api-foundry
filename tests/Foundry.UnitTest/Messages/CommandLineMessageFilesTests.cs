using System.Reflection;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.Messages;

/// <summary>The French and English message files of the command line hold the same keys (E1.21), and every refusal of <c>foundry audit</c> has its words in both.</summary>
public sealed class CommandLineMessageFilesTests
{
    private static readonly string[] AuditRefusals =
    [
        "ContractNotSupported", "ContractNotReadable.NOT_OPENAPI", "ContractNotReadable.TOO_LARGE", "ContractNotReadable.ALIASES",
        "ContractNotReadable.DUPLICATE_KEY", "ContractNotReadable.LONG_KEYS", "MicrocksUnavailable", "ImportedApiNotFound", "FileError", "GenerationImpossible",
        "usage.source-not-supported", "usage.microcks-api", "usage.address", "usage.description", "report.written",
        "audit.heading", "audit.finding", "audit.summary", "audit.level.error", "audit.level.warning", "option.contract",
        "option.sarif", "option.language", "option.microcks-url", "option.microcks-client-id", "option.microcks-client-secret-file",
        "option.microcks-token-url", "option.audit-team-space", "usage.team-space", "usage.team-space-missing", "AuditRulesInvalid",
        "AuditRulesNotReadable",
    ];

    [Fact]
    public void Both_languages_hold_the_same_keys()
    {
        Assert.Equal(
            MessageBundle.ForCommandLine(Language.English).Keys.Order(StringComparer.Ordinal),
            MessageBundle.ForCommandLine(Language.French).Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Every_refusal_and_word_of_the_audit_command_has_its_message(string tag)
    {
        var bundle = MessageBundle.ForCommandLine(tag == "fr" ? Language.French : Language.English);

        Assert.Empty(AuditRefusals.Except(bundle.Keys));
    }

    /// <summary>A team may turn on any rule: each has its title, message and explanation, or the audit would stop half-way.</summary>
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Every_audit_rule_has_its_words(string tag)
    {
        var bundle = MessageBundle.ForCommandLine(tag == "fr" ? Language.French : Language.English);
        var rules = Ruleset.Of(new RuleIdentity("payments-team", 1), RuleChoices.Of(["security"], new Dictionary<string, string>())).Rules.Values
            .Select(settled => settled.Rule.Descriptor.Identity.Id);

        Assert.Empty(rules.SelectMany(rule => new[] { "audit.title." + rule, "audit.rule." + rule, "audit.why." + rule }).Except(bundle.Keys));
    }

    /// <summary>Every check, finding reason and outcome the core publishes has its message in both languages: a missing one would stop the report half-way.</summary>
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Every_check_finding_and_outcome_has_its_message(string tag)
    {
        var bundle = MessageBundle.ForCommandLine(tag == "fr" ? Language.French : Language.English);
        var needed = Enum.GetValues<DeliveryCheck>().Select(check => "check." + check.Code())
            .Concat(Enum.GetValues<FindingReason>().Select(reason => "finding." + reason.Code()))
            .Concat(Enum.GetValues<CheckOutcome>().Select(outcome => "outcome." + outcome.ToString().ToLowerInvariant()));

        Assert.Empty(needed.Except(bundle.Keys));
    }

    /// <summary>
    /// Every reason a note on a value can give (<see cref="ValueNote"/>, and the incomplete exchange of an observed call) has
    /// its words in both languages: the report of <c>foundry generate</c> reads them strictly.
    /// </summary>
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Every_value_note_reason_has_its_message(string tag)
    {
        var bundle = MessageBundle.ForCommandLine(tag == "fr" ? Language.French : Language.English);
        var reasons = typeof(ValueNote).GetFields(BindingFlags.NonPublic | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Append(ObservedCall.Incomplete)
            .ToList();

        Assert.Equal(9, reasons.Count);
        Assert.Empty(reasons.Select(reason => "note." + reason).Except(bundle.Keys));
    }

    /// <summary>The words of the commands that drive a Foundry instance (E5.4): every key they read is in both languages.</summary>
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Every_word_of_the_instance_commands_has_its_message(string tag)
    {
        var bundle = MessageBundle.ForCommandLine(tag == "fr" ? Language.French : Language.English);

        Assert.Empty(InstanceWords.Except(bundle.Keys));
    }

    private static readonly string[] InstanceWords =
    [
        "review.heading", "review.item", "review.score.below", "review.summary", "review.summary.withdrawn", "review.merge.awaiting",
        "review.merge.merged", "review.merge.stopped", "review.approved", "review.thresholdInvalid", "decision.pending", "decision.accepted",
        "decision.rejected", "decision.automatically_accepted", "decision.withdrawn", "preview.files", "preview.file", "preview.changes",
        "preview.change", "FoundryRefused", "FoundryUnreachable", "usage.foundry-url", "usage.foundry-url-insecure", "usage.item",
        "usage.reason", "usage.api", "usage.unsafe-file", "usage.workflows", "traffic.imported", "divergences.api", "divergences.operation",
        "divergences.line", "divergences.unlisted", "divergences.unreached", "divergences.none", "divergences.unchecked", "divergences.summary",
        "workflows.workflow", "workflows.none", "workflows.blocked", "arazzo.workflow", "arazzo.step", "arazzo.proposal", "arazzo.nothing",
        "correction.heading", "correction.finding", "correction.target", "correction.blocked", "correction.next", "pr.opened", "checks.heading",
        "check.line", "foundry.review.usage.description", "foundry.review.list.usage.description", "foundry.review.accept.usage.description",
        "foundry.review.correct.usage.description", "foundry.review.reject.usage.description", "foundry.review.approve.usage.description",
        "foundry.review.download.usage.description", "foundry.review.describe.usage.description", "foundry.review.preview.usage.description",
        "foundry.traffic.usage.description", "foundry.divergences.usage.description", "foundry.workflows.usage.description",
        "foundry.correction.usage.description", "foundry.pr.usage.description", "option.review-language", "option.proposal", "option.foundry-url",
        "option.team-space-id", "option.item", "option.path", "option.value", "option.reason", "option.output", "option.title", "option.body-file",
        "option.har", "option.api", "option.workflow-contract", "option.from-traffic", "option.arazzo", "option.header", "option.output-directory",
        "option.audited-contract", "option.open", "option.repository", "option.base", "option.forge",
    ];

    [Fact]
    public void A_usage_text_is_read_as_the_file_writes_it_and_a_message_as_a_pattern()
    {
        var french = MessageBundle.ForCommandLine(Language.French);

        Assert.Equal("Le contrat d'entrée : un chemin de fichier, ou microcks:<nom de l'API>:<version> pour une API importée dans Microcks.", french.Raw("option.contract"));
        Assert.Equal("le contrat déclare deux fois l'opération GET", french.Text("DuplicateOperation", "GET"));
        Assert.Equal("unknown-key", french.Raw("unknown-key"));
    }
}
