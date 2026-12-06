namespace Foundry.Domain.Design;

/// <summary>
/// How a flow is bound to its contract (E2.4, §14), in the order the rules are tried: by the API's own name, by its
/// Microcks label <c>foundry-service-name</c>, by a line of the team's <c>.foundry/mappings.yaml</c>.
/// </summary>
public enum BindingRule
{
    ServiceName,
    MicrocksLabel,
    TeamMapping,
}

/// <summary>The written form of a <see cref="BindingRule"/>.</summary>
public static class BindingRuleExtensions
{
    /// <summary><c>service-name</c>, <c>microcks-label</c> or <c>team-mapping</c>.</summary>
    public static string Identifier(this BindingRule rule) => DesignCodes.Kebab(rule.ToString());
}
