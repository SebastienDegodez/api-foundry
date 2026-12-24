using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the .NET compiler of the person's machine (FR-505). It compiles the consumer's code against the client of their
/// repository, then against the client of this plan, out of the repository, which it only reads: nothing of the consumer is run.
/// </summary>
public interface IConsumerCompilationsGateway
{
    /// <summary>
    /// What each compilation refuses, what each of these breaking changes touches of the client, and what their published guides
    /// make of the lines they touch: fixes this compiler accepted against the client of this plan. Refused with
    /// <see cref="DotnetMissingException"/>, <see cref="ConsumerProjectMissingException"/>, <see cref="ConsumerBuildFailedException"/>,
    /// <see cref="ConsumerBuildLeavesCopyException"/> or <see cref="RepositoryChangedException"/>.
    /// </summary>
    Task<MigrationAnalysis> CompileAsync(ApiClientPlanViewModel plan, ClassifiedChanges breaking, CancellationToken cancellationToken);
}
