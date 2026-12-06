namespace Foundry.Domain.SharedKernel;

/// <summary>The Java flags that change how a pattern is read from the point they are set to the end of their group.</summary>
[Flags]
internal enum LineModes
{
    /// <summary>The default: <c>.</c> stops at line terminators, <c>^</c> and <c>$</c> read the whole text, case matters.</summary>
    None = 0,

    /// <summary><c>(?s)</c>: <c>.</c> reads line terminators too.</summary>
    DotAll = 1,

    /// <summary><c>(?m)</c>: <c>^</c> and <c>$</c> read each line.</summary>
    Multiline = 2,

    /// <summary><c>(?d)</c>: only <c>\n</c> ends a line.</summary>
    UnixLines = 4,

    /// <summary><c>(?i)</c>: case does not matter (ASCII letters only, unless <see cref="UnicodeCase"/> is set too).</summary>
    IgnoreCase = 8,

    /// <summary><c>(?u)</c>: with <see cref="IgnoreCase"/>, case folding is Unicode wide.</summary>
    UnicodeCase = 16,

    /// <summary><c>(?x)</c>: white space and <c>#</c> comments of the pattern are ignored.</summary>
    Comments = 32,
}
