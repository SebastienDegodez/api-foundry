namespace Foundry.Domain.Design;

/// <summary>A step grounded in the contract, or flagged with the reason it is not.</summary>
/// <remarks>Java <c>StepVerdict</c>, a sealed interface permitting <see cref="GroundedStep"/> and <see cref="FlaggedStep"/>.</remarks>
public interface IStepVerdict;
