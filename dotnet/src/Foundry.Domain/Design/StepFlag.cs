namespace Foundry.Domain.Design;

/// <summary>Why a step is not grounded in the contract.</summary>
#pragma warning disable CA1711 // The Java name, kept: it is a reason a step is flagged, not a [Flags] enum.
public enum StepFlag
{
    /// <summary>No step pattern matches the step, or the contract has not its operation.</summary>
    NoOperation,

    /// <summary>The operation declares no 2xx response.</summary>
    NoSuccessResponse,

    /// <summary>A captured value of an enumerated field is not one of its values.</summary>
    CriterionOutsideContract,

    /// <summary>A path parameter no link of an earlier step feeds.</summary>
    UnchainedParameter,

    /// <summary>The operation has no named example Foundry may name.</summary>
    NoExample,

    /// <summary>No named example agrees with the criteria and the earlier steps' examples.</summary>
    NoCoherentExample,

    /// <summary>The step is longer than a step may be.</summary>
    StepTooLong,

    /// <summary>The scenario has more steps than a workflow may hold.</summary>
    TooManySteps,
}
#pragma warning restore CA1711

/// <summary>What a <see cref="StepFlag"/> is written as.</summary>
public static class StepFlagExtensions
{
    /// <summary>The flag as the read model writes it: <c>NoOperation</c>.</summary>
    public static string Code(this StepFlag flag) => flag.ToString();
}
