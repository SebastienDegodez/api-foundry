namespace Foundry.Application.Traffic;

/// <summary>The export taken out of the queue and kept, and what it gave (E2.1, E2.7).</summary>
public sealed record KeptTraces(QueuedTraces Traces, ReceptionReport Report);
