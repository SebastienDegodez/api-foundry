namespace Foundry.Domain.Design;

/// <summary>
/// How a team treats the divergences of one rule (E2.6): ignored, signalled, or requiring a person's decision.
/// </summary>
public enum RuleTreatment
{
    Ignore,
    Signal,
    RequireDecision,
}

/// <summary>The written form of a <see cref="RuleTreatment"/>.</summary>
public static class RuleTreatmentExtensions
{
    /// <summary>The treatment as written: <c>require-decision</c>.</summary>
    public static string Identifier(this RuleTreatment treatment) => DesignCodes.Kebab(treatment.ToString());

    /// <summary>The treatment written so, none for any other text.</summary>
    public static RuleTreatment? Named(string identifier) =>
        Enum.GetValues<RuleTreatment>().Where(treatment => treatment.Identifier() == identifier).Select(treatment => (RuleTreatment?)treatment).FirstOrDefault();

    /// <summary>The treatment of a rule no team set: a decision for an error, a signal otherwise.</summary>
    internal static RuleTreatment Standard(DivergenceRule rule) =>
        rule.Level == DivergenceLevel.Error ? RuleTreatment.RequireDecision : RuleTreatment.Signal;
}
