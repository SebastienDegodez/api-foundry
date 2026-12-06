namespace Foundry.Domain.Design;

/// <summary>What a step of an existing Arazzo is given: an example of its operation, or the flag that says why none can be (E3.8).</summary>
/// <remarks>Java <c>StepOutcome</c>, a sealed interface permitting <see cref="GivenExample"/> and <see cref="FlaggedStep"/>.</remarks>
public interface IStepOutcome;
