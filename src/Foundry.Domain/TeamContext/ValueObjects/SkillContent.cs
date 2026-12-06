using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a skill or an agent says (E4.1): its <see cref="SkillHeading"/> and its instructions, the Markdown after its
/// front matter, trimmed. Untrusted: <see cref="SkillReading"/> checks it.
/// </summary>
public sealed record SkillContent
{
    private const char LineFeed = '\n';
    private const char Tab = '\t';

    public SkillContent(SkillHeading heading, string instructions)
    {
        Heading = heading;
        Instructions = instructions.Trim();
    }

    public SkillHeading Heading { get; }

    /// <summary>The Markdown after its front matter, trimmed.</summary>
    public string Instructions { get; }

    /// <summary>
    /// Whether a line of its description or of its instructions, both sent to the AI provider and the description shown,
    /// gives a value to a credential name, as <see cref="CredentialName"/> reads it (<see cref="SkillLine"/>): such a
    /// skill is never sent (§11 Données).
    /// </summary>
    public bool HoldsSecret() => Said().Split(["\r\n", "\r", "\n"], StringSplitOptions.None).Select(line => new SkillLine(line)).Any(line => line.GivesACredential());

    /// <summary>
    /// Whether its description or its instructions hold a control character other than a line feed or a tab: a
    /// <c>NUL</c> would stop the engine's command line, for every team.
    /// </summary>
    public bool HoldsControlCharacter() => Said().Any(character => char.IsControl(character) && character is not (LineFeed or Tab));

    /// <summary>How many characters it sends: its name, its description and its instructions.</summary>
    internal int Characters() => Stripped(Heading.Name).Length + Description().Length + Instructions.Length;

    private string Said() => Description() + LineFeed + Instructions;

    private string Description() => Stripped(Heading.Description);

    /// <summary>
    /// A name or a description, read only once <see cref="SkillDefect.NameMissing"/> and
    /// <see cref="SkillDefect.DescriptionMissing"/> found it there.
    /// </summary>
    private static string Stripped(string? text) => text!.Trim();
}
