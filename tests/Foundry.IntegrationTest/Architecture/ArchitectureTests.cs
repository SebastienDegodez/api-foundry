using System.Xml.Linq;

namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// The architecture rules of Foundry (NetArchTest), a CI gate. The rules left out are listed in
/// <c>docs/architecture/solution.md</c>. <see cref="CounterExampleTests"/> runs each of them on fixture types that break it.
/// </summary>
public sealed class ArchitectureTests
{
    // ----- Project references: the reference graph is the rule -----

    [Theory]
    [InlineData("Foundry.Domain")]
    [InlineData("Foundry.Application", "Foundry.Domain")]
    [InlineData("Foundry.Toolkit", "Foundry.Domain")]
    [InlineData("Foundry.Infrastructure", "Foundry.Application", "Foundry.Toolkit")]
    [InlineData("Foundry.Api", "Foundry.Infrastructure")]
    [InlineData("Foundry.Cli", "Foundry.Infrastructure")]
    [InlineData(Rules.EventsProject)]
    public void Project_references_only_its_inner_neighbour(string project, params string[] allowed)
    {
        var mismatch = Rules.ReferenceMismatch(XDocument.Load(ProjectFile(project)), allowed);

        Assert.True(mismatch.Length == 0, Rules.Violations(project + " references only " + string.Join(", ", allowed), mismatch));
    }

    /// <summary>
    /// The shared kernel of the domain events (<c>Foundry.SharedKernel.Events</c>) is a language with no dependency: its
    /// interfaces, no more. Only the inner layers that publish or handle events reference it (Domain, Application and
    /// Infrastructure); an entry point reaches it through Infrastructure only.
    /// </summary>
    [Fact]
    public void Shared_kernel_events_are_referenced_by_the_inner_layers_only() =>
        Assert.Empty(Rules.ReferrersOutside(
            ProjectsOfTheEvents.Select(project => (project, XDocument.Load(ProjectFile(project)))),
            Rules.EventsProject, InnerLayersOfTheEvents));

    private static readonly string[] InnerLayersOfTheEvents = ["Foundry.Domain", "Foundry.Application", "Foundry.Infrastructure"];

    private static readonly string[] ProjectsOfTheEvents = [.. InnerLayersOfTheEvents, "Foundry.Toolkit", "Foundry.Api", "Foundry.Cli"];

    // ----- Domain and Application: allow-list, then the reasons -----

    [Fact]
    public void Domain_depends_only_on_itself_and_the_language_core() =>
        Assert.Empty(Rules.DependsOnlyOn(Layer.Domain, Rules.EventsProject));

    [Fact]
    public void Application_depends_only_on_the_domain_and_the_language_core() =>
        Assert.Empty(Rules.DependsOnlyOn(Layer.Application, Layer.Domain.Namespace, Rules.EventsProject));

    /// <summary>
    /// The support code the adapters and the entry points share (<c>Foundry.Toolkit</c>: words, settings, lenient JSON, client of
    /// a Foundry instance) knows the shared kernel alone of the domain: it holds no port, no use case and no business type.
    /// </summary>
    [Fact]
    public void Toolkit_uses_no_context_no_layer_and_no_framework_but_the_configuration() =>
        Assert.Empty(Rules.DependsOnNone(Layer.Toolkit,
            [.. ContextsOfTheDomain(), Layer.Application.Namespace, Layer.Infrastructure.Namespace, Layer.Api.Namespace, Layer.Cli.Namespace,
                "Microsoft.AspNetCore", "Microsoft.Extensions.DependencyInjection", .. Rules.DatabaseAccess]));

    /// <summary>The one package of the support code: any other library belongs to an adapter or to an entry point.</summary>
    [Fact]
    public void Toolkit_references_the_configuration_abstractions_alone() =>
        Assert.Equal(["Microsoft.Extensions.Configuration.Abstractions"],
            XDocument.Load(ProjectFile("Foundry.Toolkit")).Descendants("PackageReference").Select(package => (string?)package.Attribute("Include")));

    /// <summary>The namespaces of the domain but its shared kernel, each one named so that a new context is refused too.</summary>
    private static string[] ContextsOfTheDomain() =>
    [
        .. Layer.Domain.Assembly.GetTypes().Select(type => type.Namespace).OfType<string>()
            .Where(name => name.StartsWith("Foundry.Domain.", StringComparison.Ordinal) && !name.StartsWith("Foundry.Domain.SharedKernel", StringComparison.Ordinal))
            .Distinct(),
    ];

    /// <summary>
    /// The points of a contract keep their parts apart, inside one context: what a contract declares knows nothing of the grid
    /// that judges it, and what Foundry and Microcks add knows neither.
    /// </summary>
    [Theory]
    [InlineData("Contract", "Grid", "Contributions")]
    [InlineData("Grid", "Contributions")]
    [InlineData("Contributions", "Contract", "Grid")]
    public void The_parts_of_the_points_of_a_contract_depend_one_way(string part, params string[] others)
    {
        const string context = "Foundry.Domain.ContractScores.";
        Assert.Empty(Rules.DependsOnNone(new Layer(Layer.Domain.Assembly, context + part), [.. others.Select(other => context + other)]));
    }

    [Fact]
    public void Domain_uses_no_other_layer_no_framework_and_no_technical_namespace() =>
        Assert.Empty(Rules.DependsOnNone(Layer.Domain,
            [Layer.Application.Namespace, .. Layer.OuterNamespaces, "Microsoft", .. Rules.Technical]));

    [Fact]
    public void Application_uses_no_adapter_no_entry_point_no_framework_and_no_technical_namespace() =>
        Assert.Empty(Rules.DependsOnNone(Layer.Application,
            [.. Layer.OuterNamespaces, "Microsoft.AspNetCore", "Microsoft.Extensions", "Microsoft.EntityFrameworkCore", .. Rules.Technical]));

    [Fact]
    public void Infrastructure_uses_no_entry_point() =>
        Assert.Empty(Rules.DependsOnNone(Layer.Infrastructure, Layer.Api.Namespace, Layer.Cli.Namespace));

    /// <summary>
    /// The storage of the state (#617): SQLite and Dapper stay in the adapters of the infrastructure; an entry point reaches
    /// the state only through the repositories and gateways the infrastructure wires.
    /// </summary>
    [Fact]
    public void Entry_points_use_no_database_access() =>
        Assert.Empty(Rules.DependsOnNone(Layer.Api, Rules.DatabaseAccess).Concat(Rules.DependsOnNone(Layer.Cli, Rules.DatabaseAccess)));

    /// <summary>
    /// The storage of the state in PostgreSQL (#618): no Npgsql type leaves the infrastructure. The domain, the use cases and
    /// the entry points reach the database only through the repositories and gateways the infrastructure wires.
    /// </summary>
    [Fact]
    public void Npgsql_is_used_only_by_the_infrastructure() =>
        Assert.Empty(new[] { Layer.Domain, Layer.Application, Layer.Api, Layer.Cli }.SelectMany(layer => Rules.DependsOnNone(layer, "Npgsql")));

    [Fact]
    public void Cli_uses_no_other_entry_point() =>
        Assert.Empty(Rules.DependsOnNone(Layer.Cli, Layer.Api.Namespace));

    /// <summary>
    /// A feature reads another feature only through its <c>Published</c> namespace (its queries, records and published
    /// events), or the shared code: no feature is the exception, the pipeline generation included. No known gap: the list
    /// is empty and gone.
    /// </summary>
    [Fact]
    public void Application_features_reach_another_feature_only_through_its_published_namespace() =>
        Assert.Empty(Rules.FeaturesReachOthersOnlyThroughPublished(Layer.Application, "Foundry.Application.", "Shared"));

    /// <summary>
    /// The published shared code uses no feature folder, except a feature's Published namespace.
    /// </summary>
    [Fact]
    public void Application_shared_uses_no_feature() =>
        Assert.Empty(SharedUsingAFeature(UseCaseKnownGaps.SharedUsingAFeature));

    /// <summary>
    /// Shared holds no use case: a use case is an entry point with its own folder in its feature (src/AGENTS.md section 10).
    /// No known gap.
    /// </summary>
    [Fact]
    public void No_use_case_in_Shared() =>
        Assert.Empty(Rules.UseCasesInShared(Layer.Application, "Foundry.Application."));

    /// <summary>
    /// A use case never takes another use case: it reaches another context through a port of its own feature, an adapter of
    /// Infrastructure asks the published use case. Known gaps, to move to a port feature by feature.
    /// </summary>
    [Fact]
    public void Application_use_cases_take_no_other_use_case() =>
        Assert.Empty(Rules.UseCasesTakingAUseCase(Layer.Application, UseCaseKnownGaps.TakingAUseCase));

    /// <summary>
    /// An adapter of Infrastructure never depends on a use case: it calls the upstream through its published API and
    /// translates it (the anti-corruption layer). The modules (static <c>*Module</c> classes of <c>IServiceCollection</c> extension methods) build the use cases for their
    /// adapters and run none. Known gaps, to move feature by feature.
    /// </summary>
    [Fact]
    public void Infrastructure_adapters_depend_on_no_use_case_but_the_composition_roots() =>
        Assert.Empty(Rules.TypesDependingOnAUseCase(Layer.Infrastructure, Layer.Application.Namespace,
            UseCaseKnownGaps.InfrastructureUsingAUseCase));

    /// <summary>
    /// An adapter of Infrastructure reads another context only through its published API: a type in the folder of context X
    /// uses the Application types of another context Y only from <c>Y.Published</c> (or <c>Shared</c>), and translates (the
    /// anti-corruption layer). The composition roots (static classes of <c>IServiceCollection</c> extension methods) register the
    /// implementations of several contexts and are exempt. Known gaps, to route through the published API.
    /// </summary>
    [Fact]
    public void Infrastructure_adapters_reach_another_context_only_through_its_published_namespace() =>
        Assert.Empty(Rules.AdaptersReachOtherContextsOnlyThroughPublished(Layer.Infrastructure, Layer.Application, "Foundry.Application.",
            ContextOfInfrastructureFolder, TechnicalInfrastructureFolders, "Shared", UseCaseKnownGaps.AdaptersReachingAnotherContext));

    /// <summary>
    /// A feature of Application catches the exceptions of its own namespace, of <c>Shared</c>, of the domain and of <c>System</c>
    /// only (src/AGENTS.md section 5): the adapter that reads another context translates its refusal. Infrastructure is exempt:
    /// it is where the failures are translated.
    /// </summary>
    [Fact]
    public void Application_features_catch_only_their_own_exceptions() =>
        Assert.Empty(Rules.TypesCatchingAnotherFeaturesException(Layer.Application, "Foundry.Application.", "Foundry.Domain.", "Shared",
            UseCaseKnownGaps.CatchingAnotherFeaturesException));

    /// <summary>
    /// The adapters of Infrastructure are <c>internal</c>: a public type, nested ones included, is a module (a static
    /// <c>*Module</c> class of <c>IServiceCollection</c> extension methods). No folder is exempt. No known gap.
    /// </summary>
    [Fact]
    public void Infrastructure_exposes_only_its_modules() =>
        Assert.Empty(Rules.PublicTypesOutsideModules(Layer.Infrastructure, UseCaseKnownGaps.PublicInfrastructureTypes));

    /// <summary>
    /// The Infrastructure folders that serve no single context: forges, Microcks, parsers, files, stores, messages, AI. A type of
    /// one takes its context from the Application ports it implements. A folder in neither this list nor
    /// <see cref="ContextOfInfrastructureFolder"/> fails the rule.
    /// </summary>
    private static readonly HashSet<string> TechnicalInfrastructureFolders = new(StringComparer.Ordinal)
    {
        "Ai", "ApiExamples", "ApiMetadata", "Archive", "AsyncApi", "AzureDevOps", "DomainEvents", "Draws", "ExampleCorrection", "Forges",
        "GeneratedDocuments", "GitHub", "GraphQl", "Grpc", "Http", "Messages", "Microcks", "OpenApi", "Plugin", "Rejections", "Security", "Stores", "Yaml",
    };

    /// <summary>The Infrastructure folders of a context, by the context of Application they serve.</summary>
    private static readonly Dictionary<string, string> ContextOfInfrastructureFolder = new(StringComparer.Ordinal)
    {
        ["Access"] = "Access",
        ["Design"] = "Design",
        ["Proposal"] = "Proposal",
        ["Proposals"] = "Proposal",
        ["ContractAudits"] = "ContractAudits",
        ["Traffic"] = "Traffic",
        ["Catalogue"] = "Catalogue",
        ["ImportedApis"] = "ImportedApis",
        ["TeamContext"] = "TeamSpace",
        ["Checks"] = "Proposal",
        ["HarImport"] = "Traffic",
        ["ContractCorrection"] = "ContractAudits",
        ["ContractCompatibility"] = "ContractAudits",
        ["ClientGeneration"] = "ClientGeneration",
        ["ContractScores"] = "ContractScores",
    };

    /// <summary>
    /// A <c>Published</c> namespace is the published API of a feature: its queries, records and published events. It holds
    /// no use case, depends on the language core and the shared kernel of the domain, and its own
    /// namespace only: no entity, no value object, no service, no other feature.
    /// </summary>
    [Fact]
    public void Published_namespaces_hold_no_use_case_and_depend_on_no_entity_or_other_feature() =>
        Assert.Empty(Rules.PublishedNamespaceBreaks(Layer.Application, "Foundry.Application.", "Foundry.Domain.",
            UseCaseKnownGaps.PublishedBreakingTheirContract));

    /// <summary>
    /// A domain service decides a business rule with the domain alone: it references no port (a repository, a recording,
    /// a writer or a check). The application use case that calls it reaches the outside. Known gaps, to move out of the service.
    /// </summary>
    [Fact]
    public void Domain_services_reference_no_port() =>
        Assert.Empty(Rules.DomainServicesReferencingAPort(Layer.Domain, Rules.PortNames, DomainServices, UseCaseKnownGaps.DomainServicesReferencingAPort));

    /// <summary>
    /// A command handler takes a command that carries the identifier of what it changes and returns nothing (CQS): the
    /// API service calls the command, then the query that answers. Known gaps, to change feature by feature.
    /// </summary>
    [Fact]
    public void Command_handlers_take_an_identified_command_and_return_nothing() =>
        Assert.Empty(Rules.CommandHandlersBreakingCqs(Layer.Application, UseCaseKnownGaps.CommandHandlersBreakingCqs));

    /// <summary>
    /// A use case that handles a query holds no writing port, an interface whose members write (<c>UpdateAsync</c>,
    /// <c>RecordAsync</c>…): a query changes nothing (CQS), the command that writes is sent first and the query reads what it kept. Known gaps, the
    /// read use cases that hold a gateway whose members also write: to split into a read port and a write port.
    /// </summary>
    [Fact]
    public void Query_handlers_hold_no_writing_port() =>
        Assert.Empty(Rules.QueryHandlersHoldingAWritingPort(Layer.Application, UseCaseKnownGaps.QueryHandlersHoldingAWritingPort));

    /// <summary>
    /// An application class that is neither a use case, a domain event handler nor a published implementation holds no port
    /// (a gateway or a repository): the decision it makes belongs to the domain, the port is held by the use case that
    /// reaches the outside. Known gaps, to move the decision into the domain feature by feature.
    /// </summary>
    [Fact]
    public void Application_services_hold_no_port() =>
        Assert.Empty(Rules.ClassesHoldingAPort(Layer.Application, "Foundry.Application.", "Foundry.Domain.", UseCaseKnownGaps.ClassesHoldingAPort));

    /// <summary>A use case takes at most five parameters; more means it does several things. Known gaps, to split feature by feature.</summary>
    [Fact]
    public void Application_use_cases_take_at_most_five_parameters() =>
        Assert.Empty(Rules.UseCasesOverTheParameterBound(Layer.Application, 5, UseCaseKnownGaps.OverTheParameterBound));

    /// <summary>A constructor takes at most six parameters, in the core, its adapters and the support code they share. Known gaps, to split class by class.</summary>
    [Fact]
    public void Constructors_take_at_most_six_parameters() =>
        Assert.Empty(CoreLayers.SelectMany(layer => Rules.ClassesOverTheConstructorBound(layer, 6, UseCaseKnownGaps.ConstructorsOverSixParameters)));

    private static readonly Layer[] CoreLayers = [Layer.Domain, Layer.Application, Layer.Toolkit, Layer.Infrastructure];

    /// <summary>
    /// A use case that acts for a team space checks the user's right to it through <c>IUserAuthorization</c>: the route filter
    /// of the API may refuse earlier, never instead of it (src/AGENTS.md section 11), without known gap.
    /// The ones that act for no user are no gap (<see cref="UseCaseKnownGaps.ActingForNoUser"/>).
    /// </summary>
    [Fact]
    public void Use_cases_of_a_team_space_check_the_user_s_rights() =>
        Assert.Empty(UseCasesNotCheckingTheUser([.. UseCaseKnownGaps.NotCheckingTheUser, .. UseCaseKnownGaps.ActingForNoUser]));

    private static string[] UseCasesNotCheckingTheUser(string[] knownGaps) =>
        Rules.UseCasesOfATeamSpaceNotCheckingTheUser(Layer.Application, typeof(Foundry.Domain.SharedKernel.TeamSpaceId).FullName!,
            typeof(Foundry.Application.Shared.IUserAuthorization).FullName!, knownGaps);

    /// <summary>
    /// A use case that changes something for a team space checks the user's right itself, without exception: the API refuses nothing
    /// before it (src/AGENTS.md section 11). The ones named act for no user: the team's rule and the workers run them.
    /// </summary>
    [Fact]
    public void Use_cases_that_change_a_team_space_all_check_the_user_s_rights() =>
        Assert.Empty(Rules.ChangingUseCasesNotCheckingTheUser(Layer.Application, typeof(Foundry.Domain.SharedKernel.TeamSpaceId).FullName!,
            typeof(Foundry.Application.Shared.IUserAuthorization).FullName!, typeof(Foundry.Domain.SharedKernel.PassId).FullName!, UseCaseKnownGaps.ActingForNoUser));

    /// <summary>A known gap that no longer breaks its rule leaves its list, so that it cannot break the rule again unseen.</summary>
    [Fact]
    public void Known_gaps_all_still_break_their_rule() =>
        Assert.Empty((string[])[
            .. Rules.StaleGaps(gaps => Rules.UseCasesTakingAUseCase(Layer.Application, gaps), UseCaseKnownGaps.TakingAUseCase),
            .. Rules.StaleGaps(UseCasesNotCheckingTheUser, UseCaseKnownGaps.NotCheckingTheUser),
            .. Rules.StaleGaps(UseCasesNotCheckingTheUser, UseCaseKnownGaps.ActingForNoUser),
            .. Rules.StaleGaps(gaps => Rules.UseCasesOverTheParameterBound(Layer.Application, 5, gaps), UseCaseKnownGaps.OverTheParameterBound),
            .. Rules.StaleGaps(gaps => CoreLayers.SelectMany(layer => Rules.ClassesOverTheConstructorBound(layer, 6, gaps)).ToArray(),
                UseCaseKnownGaps.ConstructorsOverSixParameters),
            .. Rules.StaleGaps(SharedUsingAFeature, UseCaseKnownGaps.SharedUsingAFeature),
            .. Rules.StaleGaps(gaps => Rules.CommandHandlersBreakingCqs(Layer.Application, gaps), UseCaseKnownGaps.CommandHandlersBreakingCqs),
            .. Rules.StaleGaps(gaps => Rules.QueryHandlersHoldingAWritingPort(Layer.Application, gaps), UseCaseKnownGaps.QueryHandlersHoldingAWritingPort),
            .. Rules.StaleGaps(gaps => Rules.ClassesHoldingAPort(Layer.Application, "Foundry.Application.", "Foundry.Domain.", gaps),
                UseCaseKnownGaps.ClassesHoldingAPort),
            .. Rules.StaleGaps(gaps => Rules.DomainServicesReferencingAPort(Layer.Domain, Rules.PortNames, DomainServices, gaps),
                UseCaseKnownGaps.DomainServicesReferencingAPort),
            .. Rules.StaleGaps(gaps => Rules.PublishedNamespaceBreaks(Layer.Application, "Foundry.Application.", "Foundry.Domain.", gaps),
                UseCaseKnownGaps.PublishedBreakingTheirContract),
            .. Rules.StaleGaps(gaps => Rules.TypesDependingOnAUseCase(Layer.Infrastructure, Layer.Application.Namespace, gaps),
                UseCaseKnownGaps.InfrastructureUsingAUseCase),
            .. Rules.StaleGaps(gaps => Rules.AdaptersReachOtherContextsOnlyThroughPublished(Layer.Infrastructure, Layer.Application, "Foundry.Application.",
                ContextOfInfrastructureFolder, TechnicalInfrastructureFolders, "Shared", gaps), UseCaseKnownGaps.AdaptersReachingAnotherContext),
            .. Rules.StaleGaps(gaps => Rules.TypesCatchingAnotherFeaturesException(Layer.Application, "Foundry.Application.", "Foundry.Domain.", "Shared", gaps),
                UseCaseKnownGaps.CatchingAnotherFeaturesException),
            .. Rules.StaleGaps(gaps => Rules.PublicTypesOutsideModules(Layer.Infrastructure, gaps), UseCaseKnownGaps.PublicInfrastructureTypes),
            .. Rules.StaleGaps(gaps => SourceLayers.SelectMany(layer => Rules.TypesBlockingOnATask(layer, gaps)).ToArray(), UseCaseKnownGaps.BlockingOnATask),
            .. Rules.StaleGaps(gaps => Rules.SourceFilesDefaultingACancellationToken(SourceRoot(), gaps), UseCaseKnownGaps.DefaultingACancellationToken),
        ]);

    private static readonly Layer[] SourceLayers = [Layer.Domain, Layer.Application, Layer.Toolkit, Layer.Infrastructure, Layer.Api, Layer.Cli];

    private static string[] SharedUsingAFeature(string[] knownGaps) =>
        Rules.SharedUsesNoFeature(Layer.Application, "Foundry.Application.", "Shared", exemptPublished: true, knownGaps);

    /// <summary>
    /// A bounded context of the domain uses only itself and the shared kernel.
    /// </summary>
    [Fact]
    public void Domain_contexts_use_no_other_context_but_the_shared_kernel() =>
        Assert.Empty(Rules.FeaturesAreIndependent(Layer.Domain, "Foundry.Domain.", "SharedKernel"));

    [Fact]
    public void Domain_shared_kernel_uses_no_context() =>
        Assert.Empty(Rules.SharedUsesNoFeature(Layer.Domain, "Foundry.Domain.", "SharedKernel"));

    /// <summary>
    /// The example generations (<c>ExampleGenerations</c> and <c>ScenarioExampleGenerations</c>, statics over the sources ports) check no right themselves (§11
    /// Isolation): the <c>Propose*</c> use cases and <c>FillExampleGapsUseCase</c> check the API ownership or the repository owner first, so they are the
    /// only ones to run it, and no adapter or entry point reaches it around them. The one other is
    /// <c>GeneratePipelineExamplesUseCase</c> (<c>foundry generate</c>, E1.6): it checks no ownership because it runs on the
    /// local team folder of the person who runs it. The composition root of the proposals (<c>ProposalModule</c>) builds
    /// the ports for them and runs nothing.
    /// </summary>
    [Fact]
    public void Only_the_Propose_use_cases_run_the_example_generation() =>
        Assert.Empty(Rules.UsedOnlyBy([Layer.Application, Layer.Infrastructure, Layer.Api, Layer.Cli],
            "Foundry.Application.Design.ExampleGenerations", Rules.GenerationEntries)
            .Concat(Rules.UsedOnlyBy([Layer.Application, Layer.Infrastructure, Layer.Api, Layer.Cli],
                "Foundry.Application.Design.ScenarioExampleGenerations", Rules.GenerationEntries)));

    /// <summary>
    /// The catalogue answers every team (§11 Isolation, NFR-02; EP-001-S03 AC-04): no type of its use cases reaches, itself
    /// or through a type of the application it is built on, a port of the private records of a team space: its
    /// dictionaries and its memory files (the team folder), its memory journal, its journals of decisions (the rejection
    /// reasons of its proposals, its divergence and path decisions), the language and wording of its pull requests
    /// (<c>IDeliverySources</c>), the merge sources of a team's automatic merges (<c>IMergeSources</c>), and the journals
    /// facades of a pull request and of a contract change (<c>IPullRequestJournals</c>, <c>IContractChangeJournal</c>, <c>IDecisionJournals</c>), and the sources of a contract change and of a team folder pull request (<c>IContractChangeSources</c>, <c>IOpenTeamFolderSources</c>). The
    /// audit at the pass reads the audit rules of the owner team only (<c>ITeamAuditRulesGateway</c>).
    /// </summary>
    [Fact]
    public void The_catalogue_reaches_no_dictionary_memory_or_decision_journal_of_a_team() =>
        Assert.Empty(Rules.FeatureReachesNone(Layer.Application, "Foundry.Application.Catalogue",
            "Foundry.Application.TeamSpace.ITeamFolderGateway",
            "Foundry.Application.TeamSpace.ITeamFolderFilesGateway",
            "Foundry.Application.TeamSpace.Published.ITeamSpaceFolderTexts",
            "Foundry.Application.TeamSpace.IMemoryJournalGateway",
            "Foundry.Application.TeamSpace.IKeptMemoryGateway",
            "Foundry.Application.Proposal.ITeamFolderRevisionSources",
            "Foundry.Application.Proposal.IDecisionJournalGateway",
            "Foundry.Application.Proposal.IKeptDecisionsGateway",
            "Foundry.Application.Design.IDivergenceDecisionJournalGateway",
            "Foundry.Application.Design.IKeptDivergenceDecisionsGateway",
            "Foundry.Application.Design.IPathDecisionJournalGateway",
            "Foundry.Application.Design.IPathPatternSources",
            "Foundry.Application.Design.ITrafficDesignSources",
            "Foundry.Application.Design.IContractCoverageSources",
            "Foundry.Application.Proposal.IDeliverySources",
            "Foundry.Application.Proposal.IMergeSources",
            "Foundry.Application.Proposal.IPullRequestJournals",
            "Foundry.Application.Proposal.IContractChangeJournal",
            "Foundry.Application.Proposal.IDecisionJournals",
            "Foundry.Application.Proposal.IContractChangeSources",
            "Foundry.Application.Proposal.IOpenTeamFolderSources"));

    // ----- The core draws and formats nothing itself -----

    [Fact]
    public void The_core_draws_only_through_a_domain_interface()
    {
        Assert.Empty(Rules.DependsOnNone(Layer.Domain, Rules.Draws));
        Assert.Empty(Rules.DependsOnNone(Layer.Application, Rules.Draws));
    }

    [Fact]
    public void The_core_formats_no_user_facing_text()
    {
        Assert.Empty(Rules.DependsOnNone(Layer.Domain, Rules.TextFormatting));
        Assert.Empty(Rules.DependsOnNone(Layer.Application, Rules.TextFormatting));
        Assert.Empty(Rules.CallsNoStringFormat(Layer.Domain));
        Assert.Empty(Rules.CallsNoStringFormat(Layer.Application));
    }

    // ----- Async: the I/O waits for the caller's token and never blocks -----

    /// <summary>
    /// No code of the source waits for a task: a blocking <c>Task.Wait</c>, <c>Result</c> or <c>GetResult</c> starves the
    /// thread the caller awaits on. An <c>await</c> is no wait. Known gaps, to make async feature by feature.
    /// </summary>
    [Fact]
    public void Source_blocks_on_no_task() =>
        Assert.Empty(SourceLayers.SelectMany(layer => Rules.TypesBlockingOnATask(layer, UseCaseKnownGaps.BlockingOnATask)));

    /// <summary>
    /// A port of the application or the domain that is asynchronous takes a <c>CancellationToken</c> last: the token of the
    /// caller reaches the I/O and cancels it. No known gap.
    /// </summary>
    [Fact]
    public void Async_ports_take_a_cancellation_token_last() =>
        Assert.Empty(Rules.AsyncMethodsWithoutTrailingToken(Layer.Application).Concat(Rules.AsyncMethodsWithoutTrailingToken(Layer.Domain)));

    /// <summary>
    /// The domain stays synchronous: its entities, value objects and domain services depend on no task and no cancellation
    /// token. The I*Repository interfaces are the one exception (the persistence of an aggregate is asynchronous). No known gap.
    /// </summary>
    [Fact]
    public void Domain_types_depend_on_no_task_but_the_repositories() =>
        Assert.Empty(Rules.TypesDependingOnAsync(Layer.Domain));

    /// <summary>
    /// No source file defaults a cancellation token (<c>CancellationToken.None</c>, a parameter defaulted to <c>default</c>):
    /// a token that nobody passes cannot cancel the I/O. Known gaps, to pass the token of the entry point instead.
    /// </summary>
    [Fact]
    public void Source_defaults_no_cancellation_token() =>
        Assert.Empty(Rules.SourceFilesDefaultingACancellationToken(SourceRoot(), UseCaseKnownGaps.DefaultingACancellationToken));

    // ----- Domain style -----

    [Fact]
    public void Domain_classes_are_sealed() => Assert.Empty(Rules.ClassesAreSealed(Layer.Domain));

    [Fact]
    public void Domain_names_use_no_abbreviation() => Assert.Empty(Rules.UsesNoAbbreviation(Layer.Domain));

    // ----- Layout and names: where the files and the ports are -----

    [Fact]
    public void Domain_exceptions_are_in_the_Exceptions_folder_of_their_context() =>
        Assert.Empty(Rules.DomainExceptionsOutsideExceptionsFolder(SourceDirectory("Foundry.Domain")));

    [Fact]
    public void Application_use_cases_are_in_a_folder_named_after_them() =>
        Assert.Empty(Rules.UseCasesOutsideTheirFolder(SourceDirectory("Foundry.Application")));

    [Fact]
    public void Application_interfaces_that_adapters_use_to_reach_the_outside_end_with_Gateway() =>
        Assert.Empty((string[])[
            .. Rules.OutsidePortsWithoutGatewaySuffix(Layer.Infrastructure, Layer.Application.Namespace),
            .. Rules.OutsidePortsWithoutGatewaySuffix(Layer.Api, Layer.Application.Namespace),
            .. Rules.OutsidePortsWithoutGatewaySuffix(Layer.Cli, Layer.Application.Namespace)]);

    // ----- The rules prove something only if the layers hold types -----

    [Theory]
    [MemberData(nameof(Layers))]
    public void The_layers_are_not_empty(string name, Layer layer) =>
        Assert.True(layer.Types().GetTypes().Any(), name + " holds no type: its rules would prove nothing");

    public static TheoryData<string, Layer> Layers => new()
    {
        { "Domain", Layer.Domain },
        { "Application", Layer.Application },
        { "Toolkit", Layer.Toolkit },
        { "Infrastructure", Layer.Infrastructure },
        { "Api", Layer.Api },
        { "Cli", Layer.Cli },
    };

    private static string SourceRoot() => Path.GetDirectoryName(SourceDirectory("Foundry.Domain"))!;

    /// <summary>The domain services: the types declared in a <c>Services</c> folder of a domain context.</summary>
    private static IReadOnlySet<string> DomainServices => Rules.DomainServiceNames(SourceDirectory("Foundry.Domain"));

    private static string SourceDirectory(string project) => Path.GetDirectoryName(ProjectFile(project))!;

    private static string ProjectFile(string project)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !directory.EnumerateFiles("*.slnx").Any())
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "src", project, $"{project}.csproj");
    }
}
