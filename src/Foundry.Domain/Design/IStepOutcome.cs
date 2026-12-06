namespace Foundry.Domain.Design;

/// <summary>What a step of an existing Arazzo is given: an example of its operation, or the flag that says why none can be (E3.8).</summary>
/// <remarks>Either a <see cref="GivenExample"/> or a <see cref="FlaggedStep"/>.</remarks>
public interface IStepOutcome;
