namespace Foundry.Domain.Design;

/// <summary>
/// The AI's answer for one gap (E4.5): the JSON value it proposes, untrusted, and the origin the value takes once its
/// field's schema accepts it (<c>ai &lt;provider&gt; &lt;model&gt;</c>, with the skill it applied, E4.1).
/// </summary>
public sealed record GapAnswer(string Json, ValueOrigin Origin);
