using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The channel on which Microcks sends the messages of an operation of an Events API, as its senders write it: the name of the operation
/// without its action, or the first of its paths that has a parameter once it sends by the parts of the address, each parameter replaced by
/// the value of the message.
/// </summary>
internal sealed class MicrocksEventAddress
{
    private const string ByParts = "URI_PARTS";
    private static readonly string[] Actions = ["SUBSCRIBE ", "PUBLISH ", "SEND ", "RECEIVE "];

    private readonly string written;

    private MicrocksEventAddress(string written)
    {
        this.written = written;
    }

    internal static MicrocksEventAddress Of(JsonTree operation)
    {
        var parted = operation.Path("dispatcher").AsText(string.Empty) == ByParts
            ? operation.Path("resourcePaths").Elements().Select(path => path.AsText(string.Empty)).FirstOrDefault(path => path.Contains('{'))
            : null;
        var name = operation.Path("name").AsText(string.Empty);
        return new(parted ?? name[(Actions.FirstOrDefault(action => name.StartsWith(action, StringComparison.Ordinal))?.Length ?? 0)..]);
    }

    /// <summary>The channel for the parts of a message (<c>/region=eu</c>); none when one of its parameters has no value.</summary>
    internal string? With(string parts)
    {
        var address = parts.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(part => part.Split('=')).Where(part => part.Length > 1)
            .Aggregate(written, (channel, part) => channel.Replace("{" + part[0] + "}", Uri.EscapeDataString(part[1]).Replace("%20", "+", StringComparison.Ordinal), StringComparison.Ordinal));
        return address.Contains('{') ? null : address;
    }
}
