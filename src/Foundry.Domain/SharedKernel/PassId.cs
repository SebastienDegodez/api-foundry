namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The identity of one scheduled pass over the team spaces (shared kernel): the hosted worker that runs the pass creates it,
/// so that the command of the pass carries an identifier and its log lines can be told from those of another pass.
/// </summary>
public sealed record PassId(Guid Value)
{
    public static PassId New() => new(Guid.NewGuid());
}
