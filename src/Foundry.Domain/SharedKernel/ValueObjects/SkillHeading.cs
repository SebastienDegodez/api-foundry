namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The front matter of a skill or an agent as its file gives it (E4.1): its <c>name</c> and its <c>description</c>,
/// each when it is a text. Untrusted: <see cref="SkillReading"/> checks them.
/// </summary>
public sealed record SkillHeading(string? Name, string? Description);
