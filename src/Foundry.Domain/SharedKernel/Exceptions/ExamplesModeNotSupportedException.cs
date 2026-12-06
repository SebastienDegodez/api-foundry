namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal of a configuration whose examples mode is neither <c>required-only</c> nor <c>complete</c> (E1.16); the
/// entry point picks the message.
/// </summary>
public sealed class ExamplesModeNotSupportedException(string mode) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ExamplesModeNotSupported";

    public string Mode { get; } = mode;
}
