namespace Foundry.Domain.Proposal;

/// <summary>
/// Why a check reports a file, as a reason code the entry point turns into a message; every reason fails its check
/// but <c>AiFile</c>, <c>SecretSuspected</c> and <c>BodyOffContract</c>, flags a person looks at (E1.10, E4.4): an example
/// whose body its schema refuses still leaves, and says which fields remain to complete or correct.
/// </summary>
public enum FindingReason
{
    OpenApiInvalid,
    ContractMissing,
    UnknownProperty,
    SchemaViolation,
    UnknownOperation,
    SecretFound,
    AiMentionMissing,
    UnrecognisedFile,
    AiFile,
    SecretSuspected,
    BodyOffContract,
    NotSentAsWritten,
    NotAnsweredAsWritten,
    VariableWithoutValue,
    SameArgumentsAsBefore,
}

/// <summary>The written form and the weight of a <see cref="FindingReason"/>.</summary>
public static class FindingReasonExtensions
{
    /// <summary>The code of the reason: <c>OpenApiInvalid</c>.</summary>
    public static string Code(this FindingReason reason) => reason.ToString();

    /// <summary>Whether a finding of this reason fails the check; the others only flag it.</summary>
    public static bool Fails(this FindingReason reason) => reason is not (FindingReason.AiFile or FindingReason.SecretSuspected or FindingReason.BodyOffContract);
}
