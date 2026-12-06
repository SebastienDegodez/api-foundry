namespace Foundry.Domain.SharedKernel;

/// <summary>A character a glob names as itself.</summary>
internal sealed record GlobLiteral(char Character) : IGlobToken
{
    public bool Repeats => false;

    public bool Accepts(char candidate) => candidate == Character;
}
