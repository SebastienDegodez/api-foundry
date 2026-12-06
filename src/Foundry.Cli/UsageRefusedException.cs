using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// A command line the command line does not accept, with the key of its message and the parameters: exit code
/// <see cref="ExitCode.Usage"/>.
/// </summary>
#pragma warning disable CA1032 // Only the constructor with a message key and its parameters means something.
internal sealed class UsageRefusedException : Exception
#pragma warning restore CA1032
{
    private readonly string key;
    private readonly object[] parameters;

    public UsageRefusedException(string key, params object[] parameters)
        : base(key)
    {
        this.key = key;
        this.parameters = parameters;
    }

    public string MessageIn(MessageBundle messages) => messages.Text(key, parameters);
}
