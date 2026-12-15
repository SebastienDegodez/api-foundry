namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// The API's examples file cannot be merged as text: not one YAML document whose root is a mapping, or its operations,
/// or the examples of one of them, not written as a block mapping; or it names another API or version. Nothing is
/// written; the message says why, for the logs.
/// </summary>
#pragma warning disable CA1032 // Only the constructor with the reason means something.
public sealed class ExamplesFileNotMergeableException(string reason) : InvalidOperationException(reason);
#pragma warning restore CA1032
