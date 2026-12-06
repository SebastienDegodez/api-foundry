using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The calls a consolidated document leaves out: those whose pattern is still to confirm, and how many others went
/// beyond the operations it holds.
/// </summary>
public sealed record PendingCalls(ValueList<PatternToConfirm> ToConfirm, int LeftOut);
