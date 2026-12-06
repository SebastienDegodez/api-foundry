namespace Foundry.Application.Design;

/// <summary>
/// A skill or an agent of the company or of the team, as the AI is asked to apply it (E4.1): its name, its description
/// and its instructions. Never a value of a contract, a traffic or a dictionary.
/// </summary>
public sealed record AskedSkill(string Name, string Description, string Instructions);
