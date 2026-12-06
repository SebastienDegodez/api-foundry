namespace Foundry.Infrastructure.Pending;

/// <summary>
/// A placeholder of <c>Pending/</c> reached: the adapter it stands for is not ported to this host yet. The host answers
/// 501 Not Implemented, so a gap of the migration never reads as a crash. Goes away with the last placeholder.
/// </summary>
public sealed class AdapterNotPortedException(string adapter) : Exception($"the {adapter} is not available on this host yet");
