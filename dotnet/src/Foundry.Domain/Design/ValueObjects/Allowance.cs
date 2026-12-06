namespace Foundry.Domain.Design;

/// <summary>
/// What one operation may still spend: places, each a field of the document, and characters of body text read.
/// </summary>
internal sealed class Allowance
{
    private int places;
    private long characters;

    internal Allowance(int places, long characters)
    {
        this.places = places;
        this.characters = characters;
    }

    internal bool Place()
    {
        bool left = places > 0;
        places -= left ? 1 : 0;
        return left;
    }

    internal bool Read(string body)
    {
        bool left = body.Length <= characters;
        characters -= left ? body.Length : 0;
        return left;
    }
}
