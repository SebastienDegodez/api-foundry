namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// The use cases that still break the use case rules. The lists only shrink: a use case that leaves one never comes back,
/// a new use case never joins one. Move each to a port of its own feature (an adapter of Infrastructure asks the published
/// use case) or split it, then remove it here.
/// </summary>
internal static class UseCaseKnownGaps
{
    public static readonly string[] TakingAUseCase =
    [
    ];

    public static readonly string[] OverTheParameterBound =
    [
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
    ];

    /// <summary>The services of Domain, Application and Infrastructure whose constructor still takes more than six parameters, measured (records and dependency-free data types are not counted).</summary>
    public static readonly string[] ConstructorsOverSixParameters =
    [
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
    ];

    /// <summary>The published shared code that still uses a feature folder (a prefix: the type and its nested types).</summary>
    public static readonly string[] SharedUsingAFeature =
    [
    ];

    /// <summary>The adapters of Infrastructure that still depend on a use case (a type name: its nested types included). Each calls its upstream's published API instead.</summary>
    public static readonly string[] InfrastructureUsingAUseCase =
    [
    ];

    /// <summary>
    /// The adapters of Infrastructure that still reach another context outside its <c>Published</c> namespace (a type name: its nested types included): none measured.
    /// What the rule does not see, listed here until it can: the shared code (<c>Application.Shared</c>) is exempt, so
    /// <c>Proposal/TeamFolderRevisionSources</c> reading <c>Shared.TeamContext</c>'s <c>ITeamFolderFilesGateway</c> and <c>ConfiguredSettings</c> waits
    /// for #743; a type of a technical folder that implements no Application port has no context and is not scanned.
    /// </summary>
    public static readonly string[] AdaptersReachingAnotherContext =
    [
    ];

    /// <summary>The types of Application that catch an exception of another feature (a type name: its nested types included), measured.</summary>
    public static readonly string[] CatchingAnotherFeaturesException =
    [
    ];

    /// <summary>The types of a feature that reach another feature outside its <c>Published</c> namespace (a type name: its nested types included).</summary>
    public static readonly string[] FeaturesReachingAnotherFeature =
    [
    ];

    /// <summary>The types of a <c>Published</c> namespace that break its contract today: none.</summary>
    public static readonly string[] PublishedBreakingTheirContract =
    [
    ];

    /// <summary>
    /// The domain services that reference a port (a type name: nested types included), measured.
    /// </summary>
    public static readonly string[] DomainServicesReferencingAPort =
    [
    ];

    /// <summary>The command handlers that break CQS today (a use case name: its command carries no identifier, or it returns a value), measured.</summary>
    public static readonly string[] CommandHandlersBreakingCqs =
    [
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.OpenTeamFolderPullRequestUseCase",
    ];

    /// <summary>The use cases that handle a query and hold a port whose members also write (a use case name), measured.</summary>
    public static readonly string[] QueryHandlersHoldingAWritingPort =
    [
        "Foundry.Application.Proposal.ListContractChangesUseCase",
        "Foundry.Application.Proposal.ListDecisionsUseCase",
        "Foundry.Application.Proposal.ListDeliveredExamplesUseCase",
        "Foundry.Application.Proposal.RetrieveAutomaticMergeUseCase",
        "Foundry.Application.TeamSpace.RetrieveTeamMemoryUseCase",
    ];

    /// <summary>The application classes that hold a port without being a use case, a handler or a published implementation (a type name), measured.</summary>
    public static readonly string[] ClassesHoldingAPort = [];

    /// <summary>The types of the source that wait for a task (<c>Task.Wait</c>, <c>Result</c>, a <c>GetResult</c> outside an await), measured.</summary>
    public static readonly string[] BlockingOnATask = [];

    /// <summary>The source files that default a cancellation token (<c>CancellationToken.None</c>, a parameter <c>= default</c>), measured.</summary>
    public static readonly string[] DefaultingACancellationToken = [];

    /// <summary>The public types of Infrastructure that are neither an Add*Module extension class nor a type of a technical module (Ai, Forges, Microcks, Stores, DomainEvents), measured.</summary>
    public static readonly string[] PublicInfrastructureTypes =
    [
        // Adapters of the parsers and files, still public: no module of their own registers them yet (made internal feature by feature).
        "Foundry.Infrastructure.ApiExamples.YamlApiExamplesWriter",
        "Foundry.Infrastructure.Archive.ZipArchiveWriter",
        "Foundry.Infrastructure.Checks.ContractValueConformance",
        "Foundry.Infrastructure.Checks.ParsedDeliveryChecks",
        "Foundry.Infrastructure.ContractCompatibility.YamlContractDescriptions",
        "Foundry.Infrastructure.ContractCompatibility.YamlContractShapes",
        "Foundry.Infrastructure.ContractCorrection.YamlContractEditor",
        "Foundry.Infrastructure.Draws.DigestDrawSource",
        "Foundry.Infrastructure.ExampleCorrection.YamlExampleCorrector",
        "Foundry.Infrastructure.GeneratedDocuments.YamlGeneratedDocuments",
        "Foundry.Infrastructure.HarImport.HarRecordings",
        "Foundry.Infrastructure.JsonTrees.JsonTree",
        "Foundry.Infrastructure.OpenApi.OpenApiContractReader",
        "Foundry.Infrastructure.OpenApi.OpenApiServerHosts",
        "Foundry.Infrastructure.Plugin.RegisteredAlgorithmDeclarations",
        "Foundry.Infrastructure.Rejections.YamlRejectionFilter",
        // Public because an entry point builds them itself (Api or Cli options and wiring), to move behind a module.
        "Foundry.Infrastructure.AzureDevOps.AzureDevOpsAccess",
        "Foundry.Infrastructure.AzureDevOps.AzureDevOpsToken",
        "Foundry.Infrastructure.GitHub.GitHubAccess",
        "Foundry.Infrastructure.GitHub.GitHubAppKey",
        "Foundry.Infrastructure.GitHub.GitHubAppPrivateKeyFile",
        "Foundry.Infrastructure.HarImport.HarLimits",
        "Foundry.Infrastructure.Settings.FoundryDurations",
        "Foundry.Infrastructure.Settings.FoundrySettings",
        // The Cli client of a running Foundry instance and its exceptions, used by the command line.
        "Foundry.Infrastructure.FoundryInstances.CommandFiles",
        "Foundry.Infrastructure.FoundryInstances.FoundryHeaderRefusedException",
        "Foundry.Infrastructure.FoundryInstances.FoundryInstance",
        "Foundry.Infrastructure.FoundryInstances.FoundryRefusedException",
        "Foundry.Infrastructure.FoundryInstances.FoundryUnreachableException",
        // The wordings of Messages, registered by the entry points, and their bundle and exception.
        "Foundry.Infrastructure.Messages.MessageBundle",
        "Foundry.Infrastructure.Messages.MessagesContractCorrectionWording",
        "Foundry.Infrastructure.Messages.MessagesContractUpdateWording",
        "Foundry.Infrastructure.Messages.MessagesOperationContextWording",
        "Foundry.Infrastructure.Messages.MessagesPullRequestWording",
        "Foundry.Infrastructure.Messages.MessagesTeamFolderWording",
        "Foundry.Infrastructure.Messages.MissingMessageException",
    ];
}
