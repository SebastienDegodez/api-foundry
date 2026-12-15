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

    /// <summary>
    /// The public types of Infrastructure, nested ones included, that are not a module (a static <c>*Module</c> class of
    /// <c>IServiceCollection</c> extension methods), measured: no folder is exempt.
    /// </summary>
    public static readonly string[] PublicInfrastructureTypes =
    [
        // Public and used by no entry point and by no public signature (checked by search): to make internal (leaf M1h).
        "Foundry.Infrastructure.Checks.ContractValueConformance",
        "Foundry.Infrastructure.ContractCompatibility.YamlContractDescriptions",
        "Foundry.Infrastructure.ContractCompatibility.YamlContractShapes",
        "Foundry.Infrastructure.ContractCorrection.YamlContractEditor",
        "Foundry.Infrastructure.ExampleCorrection.YamlExampleCorrector",
        "Foundry.Infrastructure.GeneratedDocuments.YamlGeneratedDocuments",
        "Foundry.Infrastructure.HarImport.HarRecordings",
        "Foundry.Infrastructure.OpenApi.OpenApiServerHosts",
        "Foundry.Infrastructure.AzureDevOps.AzureDevOpsAccess",
        "Foundry.Infrastructure.AzureDevOps.AzureDevOpsToken",
        "Foundry.Infrastructure.GitHub.GitHubAccess",
        "Foundry.Infrastructure.GitHub.GitHubAppKey",
        "Foundry.Infrastructure.GitHub.GitHubAppPrivateKeyFile",
        "Foundry.Infrastructure.FoundryInstances.FoundryHeaderRefusedException",
        "Foundry.Infrastructure.Messages.MessagesContractCorrectionWording",
        "Foundry.Infrastructure.Messages.MessagesContractUpdateWording",
        "Foundry.Infrastructure.Messages.MessagesOperationContextWording",
        "Foundry.Infrastructure.Messages.MessagesTeamFolderWording",
        // Built by the generation pipeline of the Cli, which holds its own adapters: to move behind a module (leaf M1i).
        "Foundry.Infrastructure.ApiExamples.YamlApiExamplesWriter",
        "Foundry.Infrastructure.Archive.ZipArchiveWriter",
        "Foundry.Infrastructure.Checks.ParsedDeliveryChecks",
        "Foundry.Infrastructure.Draws.DigestDrawSource",
        "Foundry.Infrastructure.Messages.MessagesPullRequestWording",
        "Foundry.Infrastructure.OpenApi.OpenApiContractReader",
        "Foundry.Infrastructure.Plugin.RegisteredAlgorithmDeclarations",
        "Foundry.Infrastructure.Rejections.YamlRejectionFilter",
        // Built or called by an entry point to reach Microcks or the AI start check, no module wraps them yet.
        "Foundry.Infrastructure.Ai.AiStartCheck",
        "Foundry.Infrastructure.Microcks.HttpAddresses",
        "Foundry.Infrastructure.Microcks.MicrocksHealth",
        "Foundry.Infrastructure.Microcks.MicrocksRestContracts",
        "Foundry.Infrastructure.Microcks.MicrocksServiceAccount",
        "Foundry.Infrastructure.Microcks.NoMicrocks",
        // The command line's and the Api's own client and settings types, not adapters of a port: they belong to the entry points'
        // support code, to move out of Infrastructure or behind a module.
        "Foundry.Infrastructure.FoundryInstances.CommandFiles",
        "Foundry.Infrastructure.FoundryInstances.FoundryInstance",
        "Foundry.Infrastructure.FoundryInstances.FoundryRefusedException",
        "Foundry.Infrastructure.FoundryInstances.FoundryUnreachableException",
        "Foundry.Infrastructure.HarImport.HarLimits",
        "Foundry.Infrastructure.JsonTrees.JsonTree",
        "Foundry.Infrastructure.Messages.MessageBundle",
        "Foundry.Infrastructure.Messages.MissingMessageException",
        "Foundry.Infrastructure.Settings.FoundryDurations",
        "Foundry.Infrastructure.Settings.FoundrySettings",
        // Public with no use outside Infrastructure found by search, formerly hidden by the exemption of the technical folders
        // (Ai, Forges, Microcks, Stores): to make internal after checking their public signatures.
        "Foundry.Infrastructure.Ai.CopilotCliEngine",
        "Foundry.Infrastructure.Ai.CopilotCliEngineOptions",
        "Foundry.Infrastructure.Ai.InstanceAiEngines",
        "Foundry.Infrastructure.Ai.OpenAiCompatibleEngine",
        "Foundry.Infrastructure.Ai.OpenAiEngineOptions",
        "Foundry.Infrastructure.Forges.ConsoleForgeLog",
        "Foundry.Infrastructure.Forges.ForgeMergeRoutes",
        "Foundry.Infrastructure.Forges.ForgeRoutes",
        "Foundry.Infrastructure.Forges.IForgeLog",
        "Foundry.Infrastructure.Microcks.ConsoleImporterLog",
        "Foundry.Infrastructure.Microcks.IImporterLog",
        "Foundry.Infrastructure.Microcks.ImporterRepositories",
        "Foundry.Infrastructure.Microcks.MicrocksConsoleServices",
        "Foundry.Infrastructure.Microcks.MicrocksRestExamples",
        "Foundry.Infrastructure.Stores.SqliteStateDatabase",
    ];
}
