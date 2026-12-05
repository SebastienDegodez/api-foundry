using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a sequence of draws depends on: the team's seed (E1.7) and the subject drawn for, the algorithm and the field of
/// one generated value.
/// </summary>
public sealed record DrawKey(Seed Seed, string Subject)
{
    /// <summary>The seed then the subject, one per line: the text a source draws from.</summary>
    public string Text() => Seed.Value + "\n" + Subject;
}
