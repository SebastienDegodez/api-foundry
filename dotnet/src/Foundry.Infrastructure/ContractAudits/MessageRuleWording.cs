using Foundry.Domain.Contract;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>The words of the rules, from the command line's message files (E1.21).</summary>
public sealed class MessageRuleWording(MessageBundle messages) : IRuleWording
{
    public string Title(RuleIdentity rule) => messages.Text("audit.title." + rule.Id);

    public string Message(RuleIdentity rule, IReadOnlyList<string> arguments) =>
        messages.Text("audit.rule." + rule.Id, [.. arguments]);

    public string Explanation(RuleIdentity rule) => messages.Text("audit.why." + rule.Id);
}
