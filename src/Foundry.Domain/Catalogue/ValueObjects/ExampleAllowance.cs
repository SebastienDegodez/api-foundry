namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a call may still hold: the values of its example or the types its query crosses, a few types that hold one another asking for
/// millions, and the lists and objects opened within one another.
/// </summary>
internal sealed class ExampleAllowance(int left, int levels = 0)
{
    private int left = left;
    private int levels = levels;

    /// <summary>Takes one; refused once none is left.</summary>
    internal bool Takes() => left-- > 0;

    /// <summary>What is written within a list or an object; none, and the allowance is exceeded, once no level is left.</summary>
    internal T? Within<T>(Func<T?> written)
        where T : class
    {
        if (levels == 0)
        {
            left = -1;
            return null;
        }

        levels--;
        var held = written();
        levels++;
        return held;
    }

    /// <summary>Whether one was refused.</summary>
    internal bool IsExceeded() => left < 0;
}
