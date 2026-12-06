namespace Foundry.Domain.Design;

/// <summary>A step grounded in the contract, or flagged with the reason it is not.</summary>
/// <remarks>Either a <see cref="GroundedStep"/> or a <see cref="FlaggedStep"/>.</remarks>
public interface IStepVerdict;
