namespace Foundry.Domain.Design;

/// <summary>
/// The ranks of the value resolution of PRD §9, in their order: for each field, the first rank that gives a value wins
/// (E1.8). <c>Technique</c> comes before them all: the value a technique sets on the field it varies is not resolved, it
/// is the example's reason to exist (E1.2, E1.12). <c>Guesses</c> comes after them all: the value
/// <c>generators.format</c> only guesses for a number without maximum, or for a free text, is asked after the AI, so that an AI the team space
/// allows fills that gap first, and is the value otherwise (E4.5).
/// </summary>
public enum ValueRank
{
    Technique,
    Contract,
    Gherkin,
    Dictionary,
    Memory,
    Generators,
    Ai,
    Guesses,
}
