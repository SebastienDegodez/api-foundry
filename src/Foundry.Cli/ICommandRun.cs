using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>A command that runs: it answers its exit code, and tells what stopped it in the language of the person who asked.</summary>
internal interface ICommandRun
{
    /// <summary>The words of the command: the person's language, known once the command has read its options.</summary>
    MessageBundle Messages { get; }

    /// <summary>Runs the command; the token is the Ctrl+C of the person, passed down to every async call of the command.</summary>
    Task<int> RunAsync(CancellationToken cancellation);
}
