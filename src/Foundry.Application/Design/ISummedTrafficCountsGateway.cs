namespace Foundry.Application.Design;

/// <summary>
/// Port: where the sum of the counts of every replica is kept for each team space (FR-102, FR-103), written by
/// <see cref="SumTrafficCountsUseCase"/> and read by <see cref="ReadTrafficCountsUseCase"/>. Its members come with the
/// sum they keep.
/// </summary>
public interface ISummedTrafficCountsGateway;
