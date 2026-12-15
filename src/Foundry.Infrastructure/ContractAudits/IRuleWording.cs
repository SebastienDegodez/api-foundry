using Foundry.Domain.Contract;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The words of an audit rule, from the message files of the entry point that writes the report (E1.21): the core returns
/// a rule and its arguments, never text.
/// </summary>
internal interface IRuleWording
{
    /// <summary>The rule's name: « Unresolved reference ».</summary>
    string Title(RuleIdentity rule);

    /// <summary>The finding as a person reads it: « Unresolved reference #/components/schemas/Adress ».</summary>
    string Message(RuleIdentity rule, IReadOnlyList<string> arguments);

    /// <summary>Why the rule matters.</summary>
    string Explanation(RuleIdentity rule);
}
