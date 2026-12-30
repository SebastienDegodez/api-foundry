namespace Foundry.Domain.Catalogue;

/// <summary>The messages an example is being written of, one within another: none is opened within itself, so that the example ends.</summary>
internal sealed class GrpcCrossing(GrpcTypes types)
{
    private readonly HashSet<string> crossed = new(StringComparer.Ordinal);

    /// <summary>The value an example takes of the enumeration of that full name; none for another type.</summary>
    internal string? Example(string type) => types.Enumeration(type)?.Example();

    /// <summary>What is written of the message of that full name; none when nobody holds it, or within itself.</summary>
    internal T? Into<T>(string type, Func<GrpcMessage, T?> written)
        where T : class
    {
        if (types.Message(type) is not { } message || !crossed.Add(type))
        {
            return null;
        }

        var held = written(message);
        crossed.Remove(type);
        return held;
    }
}
