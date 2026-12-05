using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What the AI is asked with, beside the gaps (E1.7, E4.1): the model of the provider and the skills sent, each as the AI
/// reads it (its name, description and instructions). Another model, or a skill whose text a pull request changed,
/// changes what the AI would answer: the outputs written with the former ones are asked again. A commit that left every
/// skill as it was changes nothing.
/// </summary>
public sealed record AskedWith
{
    public AskedWith(string model, ValueList<string> skills)
    {
        ArgumentNullException.ThrowIfNull(model);
        Model = model;
        Skills = skills;
    }

    public string Model { get; }

    public ValueList<string> Skills { get; }

    /// <summary>The text the print of an operation is computed from.</summary>
    internal string Text() => Model + '\n' + string.Join('\n', Skills);
}
