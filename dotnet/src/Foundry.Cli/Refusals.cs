using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// Turns what stopped a run into its message, in the person's language, and its exit code: a usage error
/// (<see cref="ExitCode.Usage"/>), any other refusal of the core or of a file (<see cref="ExitCode.Impossible"/>). The
/// refusals of the commands not ported yet (generate, review, traffic…) join the list with their command.
/// </summary>
internal sealed class Refusals(MessageBundle messages, TextWriter errors)
{
    public int ExitCodeOf(Exception refusal)
    {
        if (refusal is UsageRefusedException usage)
        {
            errors.Write(usage.MessageIn(messages) + "\n");
            return ExitCode.Usage;
        }
        errors.Write(Impossible(refusal) + "\n");
        return ExitCode.Impossible;
    }

    private string Impossible(Exception refusal) => refusal switch
    {
        ContractNotSupportedException => messages.Text("ContractNotSupported"),
        ContractNotReadableException unreadable => messages.Text("ContractNotReadable." + unreadable.Reason.Code()),
        MicrocksUnavailableException => messages.Text("MicrocksUnavailable"),
        ImportedApiNotFoundException notFound => messages.Text("ImportedApiNotFound", notFound.Api.DisplayName()),
        IOException file => messages.Text("FileError", file.Message),
        _ => messages.Text("GenerationImpossible", refusal.GetType().FullName + ": " + refusal.Message),
    };
}
