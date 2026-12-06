using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The words of the rules (E1.21): from the command line's message files (<c>audit.*</c>), or from the HTTP API's
/// (<c>ui.audit.*</c>, Java's <c>MessagesRuleWording</c>, see <see cref="OfHttpApi"/>).
/// </summary>
public sealed class MessageRuleWording(MessageBundle messages, string prefix) : IRuleWording
{
    /// <summary>The words of the command line's message files.</summary>
    public MessageRuleWording(MessageBundle messages)
        : this(messages, "audit.")
    {
    }

    /// <summary>The words of the HTTP API's message files in this language: the SARIF report of <c>GET /api/audits/sarif</c>.</summary>
    public static MessageRuleWording OfHttpApi(Language language) => new(MessageBundle.For(language), "ui.audit.");

    public string Title(RuleIdentity rule) => messages.Text(prefix + "title." + rule.Id);

    public string Message(RuleIdentity rule, IReadOnlyList<string> arguments) =>
        messages.Text(prefix + "rule." + rule.Id, [.. arguments]);

    public string Explanation(RuleIdentity rule) => messages.Text(prefix + "why." + rule.Id);
}
