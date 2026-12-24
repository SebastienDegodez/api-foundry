namespace Foundry.Cli;

/// <summary>
/// The exit codes of the command line (E1.6, E5.4): they reflect the validity of the artefacts Foundry produced, or a
/// divergence it found, never the conformance of an implementation.
/// </summary>
internal static class ExitCode
{
    /// <summary>The artefacts are valid: no check failed.</summary>
    public const int Valid = 0;

    /// <summary>The run could not happen: contract, Microcks, Foundry, file.</summary>
    public const int Impossible = 1;

    /// <summary>An audit found a finding of level error (E1.9): <c>foundry audit</c>.</summary>
    public const int ErrorFound = 2;

    /// <summary>A check failed on what the Foundry instance would deliver (a correction, a workflow), or it blocks the delivery.</summary>
    public const int CheckFailed = 2;

    /// <summary><c>foundry divergences</c> listed a divergence between a contract and its traffic (E2.9): the pipeline stops on it.</summary>
    public const int DivergenceFound = 2;

    /// <summary><c>foundry generate --merge-into</c>: no example is new, the API's examples file is not rewritten (#624), so a pipeline opens no pull request.</summary>
    public const int NothingNew = 3;

    /// <summary>
    /// <c>foundry call</c>, an operation called or the operations of an API listed: nothing was sent, as the call is not one the contract or the catalogue takes (an argument missing or
    /// refused, an unknown operation or API, a write outside the mock that was not allowed). The three codes of <c>foundry call</c> are its own: they tell what the answer is
    /// for the contract (FR-503), and the other commands keep theirs (<see cref="Usage"/> for a command line they do not accept).
    /// </summary>
    public const int CallUsage = 1;

    /// <summary><c>foundry call</c>: the mock answered an error of the request (4xx) the contract declares.</summary>
    public const int CallDeclaredError = 2;

    /// <summary>
    /// <c>foundry call</c>: an answer the contract does not declare, whatever its status, a 5xx even declared, or no answer of the
    /// mock or of the Foundry instance (network, delay).
    /// </summary>
    public const int CallUnexpected = 3;

    /// <summary>The command line is not one the command line understands (sysexits EX_USAGE).</summary>
    public const int Usage = 64;

    /// <summary>The run was interrupted by Ctrl+C (SIGINT) or SIGTERM: 128 plus the number of SIGINT, the shell's convention.</summary>
    public const int Interrupted = 130;
}
