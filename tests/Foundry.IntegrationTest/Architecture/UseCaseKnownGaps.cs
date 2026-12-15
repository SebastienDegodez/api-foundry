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

    /// <summary>The adapters of Infrastructure that still reach another context outside its <c>Published</c> namespace (a type name: its nested types included), measured: none reaches TeamSpace, the others implement a port of Design, Proposal or ContractAudits.</summary>
    public static readonly string[] AdaptersReachingAnotherContext =
    [
        "Foundry.Infrastructure.Catalogue.PublishedContractTexts",
        "Foundry.Infrastructure.Catalogue.TestDesignImportedContracts",
        "Foundry.Infrastructure.ContractAudits.DesignContractDepartures",
        "Foundry.Infrastructure.ContractAudits.SqliteContractAudits",
        "Foundry.Infrastructure.Design.SqlitePathDecisionJournal",
        "Foundry.Infrastructure.Proposals.GovernedUpdates",
        "Foundry.Infrastructure.Proposals.TrafficContractConsolidation",
        "Foundry.Infrastructure.TeamContext.DesignBranchFiles",
        "Foundry.Infrastructure.TeamContext.FileSystemTeamFolder",
        "Foundry.Infrastructure.TeamContext.OpenTeamFolderSources",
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
}
