namespace Foundry.Domain.Design;

/// <summary>
/// Who is right on a divergence, as a person of the team that owns its API decides it (E2.10, principle 1): the
/// contract is outdated, the implementation looks wrong, or the divergence's rule is ignored for its API (E2.6).
/// </summary>
public enum DivergenceChoice
{
    ContractOutdated,
    ImplementationSuspect,
    RuleIgnored,
}

/// <summary>The written form of a <see cref="DivergenceChoice"/>.</summary>
public static class DivergenceChoiceExtensions
{
    /// <summary>The choice as written: <c>contract-outdated</c>.</summary>
    public static string Identifier(this DivergenceChoice choice) => DesignCodes.Kebab(choice.ToString());

    /// <summary>The choice written so, none for any other text.</summary>
    public static DivergenceChoice? Named(string identifier) =>
        Enum.GetValues<DivergenceChoice>().Where(choice => choice.Identifier() == identifier).Select(choice => (DivergenceChoice?)choice).FirstOrDefault();
}
