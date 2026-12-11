namespace Foundry.Domain.Design;

/// <summary>What one call was read on (E2.9, FR-103): the scopes it could be judged on, and the declared body fields it carries.</summary>
internal sealed class ReadPlaces
{
    private readonly JudgedScopes judged = new();
    private readonly CarriedFields carried = new();

    internal void Judge(string scope) => judged.Judge(scope);

    internal void MarkPresent(BodyFieldPlace field) => carried.MarkPresent(field);

    /// <summary>These places and those of a part of the same call.</summary>
    internal void Keep(ReadPlaces other)
    {
        judged.Keep(other.judged);
        carried.Keep(other.carried);
    }

    internal IReadOnlySet<string> Judged() => judged.Judged();

    internal IReadOnlySet<BodyFieldPlace> PresentFields() => carried.PresentFields();
}
