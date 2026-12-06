using System.Runtime.CompilerServices;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// What a contract may cost to read. A hostile contract (a few schemas that reference each other, or a chain of thousands) makes
/// swagger-parser expand without end or recurse until the stack is gone; here the reading is refused instead: it spends one
/// unit of work for each schema node the dereferencing, the resolution and the translation visit, and refuses past
/// <see cref="Limit"/> units, and it refuses when the stack runs short. The largest reference contract reads in a small fraction
/// of the limit (see <c>docs/migration/lessons/m6-adapters.md</c>).
/// </summary>
internal static class ReadingLimits
{
    /// <summary>The work one contract may cost: schema nodes visited, cloned or compared.</summary>
    public const long Limit = 200_000;

    [ThreadStatic]
    private static long spent;

    [ThreadStatic]
    private static long peak;

    /// <summary>The most work any reading of this thread spent (for the proof that the corpus stays far below the limit).</summary>
    public static long Peak => peak;

    public static void Begin() => spent = 0;

    /// <summary>Spends <paramref name="units"/> of work, and checks that the stack holds one more level of recursion.</summary>
    public static void Spend(long units = 1)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();
        spent += units;
        if (spent > peak)
        {
            peak = spent;
        }

        if (spent > Limit)
        {
            throw new ReadingLimitException();
        }
    }
}

/// <summary>The contract costs more to read than <see cref="ReadingLimits.Limit"/> allows.</summary>
internal sealed class ReadingLimitException : Exception
{
    public ReadingLimitException()
        : base("The contract costs more to read than the limit allows.")
    {
    }

    public ReadingLimitException(string message)
        : base(message)
    {
    }

    public ReadingLimitException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
