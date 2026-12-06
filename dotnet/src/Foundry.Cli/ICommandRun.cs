using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>A command that runs: it answers its exit code, and tells what stopped it in the language of the person who asked.</summary>
internal interface ICommandRun
{
    /// <summary>The words of the command: the person's language, known once the command has read its options.</summary>
    MessageBundle Messages { get; }

    int Run();
}
