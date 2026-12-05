namespace Foundry.Domain.SharedKernel;

/// <summary>
/// One step of a <see cref="FileGlob"/>: which character it accepts, and whether it may accept any number of them (a
/// wildcard <c>*</c> or <c>**</c>) or exactly one.
/// </summary>
internal interface IGlobToken
{
    bool Repeats { get; }

    bool Accepts(char character);
}
