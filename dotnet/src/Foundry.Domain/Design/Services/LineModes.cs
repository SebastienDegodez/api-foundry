namespace Foundry.Domain.Design;

/// <summary>The Java flags that decide what a line is.</summary>
[Flags]
internal enum LineModes
{
    /// <summary>The default: <c>.</c> stops at line terminators, <c>^</c> and <c>$</c> read the whole text.</summary>
    None = 0,

    /// <summary><c>(?s)</c>: <c>.</c> reads line terminators too.</summary>
    DotAll = 1,

    /// <summary><c>(?m)</c>: <c>^</c> and <c>$</c> read each line.</summary>
    Multiline = 2,

    /// <summary><c>(?d)</c>: only <c>\n</c> ends a line.</summary>
    UnixLines = 4,
}
