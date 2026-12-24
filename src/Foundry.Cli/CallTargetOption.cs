namespace Foundry.Cli;

/// <summary>
/// The two targets of <c>foundry call</c> (FR-502), the only values <c>--target</c> takes, written exactly so: the mock, which
/// is the default, and the recette its owner team declared. No address is a target. What was written instead is never repeated:
/// it may be a secret, or an escape sequence.
/// </summary>
internal static class CallTargetOption
{
    public const string Mock = "mock";
    public const string Recette = "recette";

    /// <summary>The target this option names; refused with <see cref="UsageRefusedException"/> when it is neither.</summary>
    public static string Of(string? written) => written switch
    {
        null or Mock => Mock,
        Recette => Recette,
        _ => throw new UsageRefusedException("call.target"),
    };
}
