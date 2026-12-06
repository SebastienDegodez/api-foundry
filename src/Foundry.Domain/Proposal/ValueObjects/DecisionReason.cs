namespace Foundry.Domain.Proposal;

/// <summary>The reason a person gives for a decision, as they wrote it; empty when they give none (E1.13).</summary>
public sealed record DecisionReason(string Text)
{
    public string Text { get; } = Text ?? throw new ArgumentNullException(nameof(Text));

    public static DecisionReason None()
    {
        return new DecisionReason("");
    }
}
