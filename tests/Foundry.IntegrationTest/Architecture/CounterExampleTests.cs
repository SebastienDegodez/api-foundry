using System.Xml.Linq;

namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// Each rule of <see cref="ArchitectureTests"/> run on fixture types that break it: a rule that cannot fail proves
/// nothing. A fixture type must appear in the violations the rule returns.
/// </summary>
public sealed class CounterExampleTests
{
    private const string Fixtures = "Foundry.IntegrationTest.Architecture.Fixtures";

    private static readonly System.Reflection.Assembly Here = typeof(CounterExampleTests).Assembly;

    private static readonly Layer Domain = new(Here, Fixtures + ".Domain");
    private static readonly Layer Application = new(Here, Fixtures + ".Application");
    private static readonly Layer Infrastructure = new(Here, Fixtures + ".Infrastructure");

    private static readonly string[] OuterThanApplication = [Fixtures + ".Infrastructure", Fixtures + ".EntryPoint"];

    // ----- Project references -----

    [Fact]
    public void Project_rule_fails_on_a_reference_beyond_the_inner_neighbour()
    {
        var project = XDocument.Parse("""
            <Project><ItemGroup>
              <ProjectReference Include="../Foundry.Application/Foundry.Application.csproj" />
              <ProjectReference Include="..\Foundry.Domain\Foundry.Domain.csproj" />
            </ItemGroup></Project>
            """);

        Assert.Equal(["Foundry.Domain"], Rules.ReferenceMismatch(project, "Foundry.Application"));
    }

    [Fact]
    public void Project_rule_does_not_count_a_Roslyn_analyzer_as_a_reference()
    {
        var project = XDocument.Parse("""
            <Project><ItemGroup>
              <ProjectReference Include="../Foundry.Analyzers/Foundry.Analyzers.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
            </ItemGroup></Project>
            """);

        Assert.Empty(Rules.ReferenceMismatch(project));
    }

    // Embedded as a resource, the generator of foundry migrate is no dependency; linked, it would bring Roslyn in the executables.
    [Theory]
    [InlineData("Foundry.MigrationFixes", "OutputItemType=\"MigrationFixes\" ReferenceOutputAssembly=\"false\"")]
    [InlineData("Foundry.MigrationFixes", "OutputItemType=\"MigrationFixes\"", "Foundry.MigrationFixes")]
    [InlineData("Foundry.MigrationFixes", "ReferenceOutputAssembly=\"false\"", "Foundry.MigrationFixes")]
    [InlineData("Foundry.Domain", "OutputItemType=\"MigrationFixes\" ReferenceOutputAssembly=\"false\"", "Foundry.Domain")]
    public void Project_rule_lets_the_generator_of_foundry_migrate_be_embedded_and_not_referenced(string project, string attributes, params string[] violations) =>
        Assert.Equal(violations, Rules.ReferenceMismatch(XDocument.Parse($"""<Project><ItemGroup><ProjectReference Include="../{project}/{project}.csproj" {attributes} /></ItemGroup></Project>""")));

    [Fact]
    public void Project_rule_fails_on_a_missing_inner_reference()
    {
        var project = XDocument.Parse("<Project />");

        Assert.Equal(["missing Foundry.Application"], Rules.ReferenceMismatch(project, "Foundry.Application"));
    }

    [Fact]
    public void Shared_kernel_events_rule_fails_on_a_reference_from_an_entry_point()
    {
        var api = XDocument.Parse("""
            <Project><ItemGroup>
              <ProjectReference Include="..\Foundry.SharedKernel.Events\Foundry.SharedKernel.Events.csproj" />
            </ItemGroup></Project>
            """);

        Assert.Equal(["Foundry.Api"], Rules.ReferrersOutside([("Foundry.Api", api)], Rules.EventsProject, "Foundry.Infrastructure"));
    }

    // ----- Allow-list -----

    [Theory]
    [InlineData("DomainReachingApplication")]
    [InlineData("DomainReachingFramework")]
    public void Domain_allow_list_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.DependsOnlyOn(Domain));

    [Theory]
    [InlineData("ApplicationReachingInfrastructure")]
    [InlineData("ApplicationReachingEntryPoint")]
    [InlineData("ApplicationReachingAspNetCore")]
    [InlineData("ApplicationReachingExtensions")]
    public void Application_allow_list_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Application." + type, Rules.DependsOnlyOn(Application, Fixtures + ".Domain"));

    // ----- Reasons -----

    [Theory]
    [InlineData("DomainReachingApplication")]
    [InlineData("DomainReachingFramework")]
    [InlineData("DomainDoingIo")]
    [InlineData("DomainCallingTheNetwork")]
    public void Domain_reasons_fail_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type,
            Rules.DependsOnNone(Domain, [Fixtures + ".Application", "Microsoft", .. Rules.Technical]));

    [Theory]
    [InlineData("ApplicationReachingInfrastructure")]
    [InlineData("ApplicationReachingEntryPoint")]
    [InlineData("ApplicationReachingAspNetCore")]
    [InlineData("ApplicationReachingExtensions")]
    [InlineData("ApplicationCallingHttp")]
    [InlineData("ApplicationReadingAStream")]
    public void Application_reasons_fail_on(string type) =>
        Assert.Contains(Fixtures + ".Application." + type,
            Rules.DependsOnNone(Application, [.. OuterThanApplication, "Microsoft.AspNetCore", "Microsoft.Extensions", .. Rules.Technical]));

    [Fact]
    public void Infrastructure_rule_fails_on_an_adapter_that_uses_an_entry_point() =>
        Assert.Contains(Fixtures + ".Infrastructure.InfrastructureReachingEntryPoint",
            Rules.DependsOnNone(Infrastructure, Fixtures + ".EntryPoint"));

    [Fact]
    public void Database_access_rule_fails_on_an_entry_point_that_opens_a_SQLite_connection() =>
        Assert.Contains(Fixtures + ".Cli.CommandLineOpeningADatabase",
            Rules.DependsOnNone(new Layer(Here, Fixtures + ".Cli"), Rules.DatabaseAccess));

    [Fact]
    public void Npgsql_rule_fails_on_a_use_case_that_opens_a_PostgreSQL_connection() =>
        Assert.Contains(Fixtures + ".Application.ApplicationOpeningAPostgreSqlConnection", Rules.DependsOnNone(Application, "Npgsql"));

    [Fact]
    public void Adapter_rule_fails_on_an_adapter_and_on_a_root_not_named_module_that_depend_on_a_use_case_but_spares_the_module()
    {
        var violations = Rules.TypesDependingOnAUseCase(Infrastructure, Fixtures + ".Application");

        Assert.Equal([Fixtures + ".Infrastructure.AdapterCallingUseCase", Fixtures + ".Infrastructure.CompositionRootServices"], violations);
    }

    [Fact]
    public void Adapter_context_rule_fails_on_an_adapter_that_uses_another_context_outside_its_published_namespace()
    {
        var violations = Rules.AdaptersReachOtherContextsOnlyThroughPublished(
            Infrastructure, Application, Fixtures + ".Application.", OrderingFolder, TechnicalFolder);

        Assert.Equal(
            [
                Fixtures + ".Infrastructure.Ordering.AdapterReadingShippingDirectly",
                Fixtures + ".Infrastructure.Ordering.OrderingComposition",
                Fixtures + ".Infrastructure.Technical.AdapterOfOrdersReadingShippingDirectly",
                Fixtures + ".Infrastructure.Unlisted (folder mapped to no context and not technical)",
            ],
            violations);
    }

    [Fact]
    public void Public_surface_rule_flags_every_public_type_that_is_no_module_and_spares_a_module_and_an_internal_type()
    {
        var surface = new Layer(Here, Fixtures + ".PublicSurface");

        var violations = Rules.PublicTypesOutsideModules(surface);

        Assert.Equal(
        [
            Fixtures + ".PublicSurface.Orders.NestedHolderModule+Options",
            Fixtures + ".PublicSurface.Orders.NoExtensionStatics",
            Fixtures + ".PublicSurface.Orders.OrdersServices",
            Fixtures + ".PublicSurface.Orders.PublicAdapter",
            Fixtures + ".PublicSurface.Technical.ExposedByATechnicalFolder",
        ],
            violations);
    }

    private static readonly Dictionary<string, string> OrderingFolder = new(StringComparer.Ordinal) { ["Ordering"] = "Ordering" };

    private static readonly HashSet<string> TechnicalFolder = new(StringComparer.Ordinal) { "Technical" };

    [Fact]
    public void Catch_rule_fails_on_a_feature_that_catches_another_features_exception_but_spares_its_own_and_the_common_ones() =>
        Assert.Equal(
            [Fixtures + ".Application.Billing.CatchingAnotherFeature", Fixtures + ".Application.Billing.FilteringAnotherFeature"],
            Rules.TypesCatchingAnotherFeaturesException(Application, Fixtures + ".Application.", Fixtures + ".Domain."));

    [Fact]
    public void Cli_rule_fails_on_a_command_line_that_uses_another_entry_point() =>
        Assert.Contains(Fixtures + ".Cli.CommandLineReachingAnotherEntryPoint",
            Rules.DependsOnNone(new Layer(Here, Fixtures + ".Cli"), Fixtures + ".EntryPoint"));

    [Fact]
    public void Feature_rule_fails_on_a_feature_that_uses_another_one()
    {
        var violations = Rules.FeaturesAreIndependent(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features.");

        Assert.Contains(Fixtures + ".Features.Alpha.UsesBeta", violations);
    }

    [Fact]
    public void Feature_rule_leaves_out_a_tolerated_gap()
    {
        var violations = Rules.FeaturesAreIndependent(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features.", "Shared", ("Alpha", "Beta"));

        Assert.DoesNotContain(Fixtures + ".Features.Alpha.UsesBeta", violations);
    }

    [Fact]
    public void Published_rule_fails_on_a_feature_that_reads_another_outside_its_published_namespace() =>
        Assert.Equal([Fixtures + ".Features.Alpha.UsesBeta"],
            Rules.FeaturesReachOthersOnlyThroughPublished(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features."));

    [Fact]
    public void Published_contract_rule_fails_on_an_entity_or_a_use_case_in_a_published_namespace() =>
        Assert.Equal(
            [Fixtures + ".Application.Ordering.Published.EntityHolder", Fixtures + ".Application.Ordering.Published.ListOrdersUseCase", Fixtures + ".Application.Ordering.Published.PublisherHolder", Fixtures + ".Application.Ordering.Published.ShippingHolder", Fixtures + ".Application.Ordering.Published.ValueObjectHolder"],
            Rules.PublishedNamespaceBreaks(Application, Fixtures + ".Application.", Fixtures + ".Domain."));

    [Fact]
    public void Published_contract_rule_allows_a_published_event_implementing_a_shared_kernel_event() =>
        Assert.DoesNotContain(Fixtures + ".Application.Ordering.Published.OrderPlaced",
            Rules.PublishedNamespaceBreaks(Application, Fixtures + ".Application.", Fixtures + ".Domain."));

    [Fact]
    public void Published_contract_rule_fails_on_a_published_type_holding_the_event_publisher() =>
        Assert.Contains(Fixtures + ".Application.Ordering.Published.PublisherHolder",
            Rules.PublishedNamespaceBreaks(Application, Fixtures + ".Application.", Fixtures + ".Domain."));

    [Fact]
    public void Published_contract_rule_allows_a_published_type_holding_a_shared_kernel_type_and_a_sibling_published_type() =>
        Assert.DoesNotContain(Fixtures + ".Application.Ordering.Published.PricedOrderView",
            Rules.PublishedNamespaceBreaks(Application, Fixtures + ".Application.", Fixtures + ".Domain."));

    [Fact]
    public void Domain_service_rule_fails_on_a_service_that_reads_through_a_port() =>
        Assert.Equal([Fixtures + ".Domain.Ordering.Services.PricingService"],
            Rules.DomainServicesReferencingAPort(Domain, Rules.PortNames, new HashSet<string>(StringComparer.Ordinal)));

    [Fact]
    public void Command_rule_fails_on_a_handler_that_returns_a_value_or_takes_a_command_without_identifier_but_spares_the_team_space_as_identifier_in_the_team_space_context() =>
        Assert.Equal([
            Fixtures + ".Application.NamelessAsyncUseCase", Fixtures + ".Application.NamelessUseCase",
            Fixtures + ".Application.ReturningAsyncUseCase", Fixtures + ".Application.ReturningUseCase",
            Fixtures + ".Application.ScopedOnlyUseCase"],
            Rules.CommandHandlersBreakingCqs(Application));

    [Fact]
    public void Query_rule_fails_on_a_query_handler_holding_a_port_that_writes_directly_or_by_inheritance_but_spares_reads_and_commands() =>
        Assert.Equal([Fixtures + ".Application.InheritingWritingQueryUseCase", Fixtures + ".Application.WritingQueryUseCase"],
            Rules.QueryHandlersHoldingAWritingPort(Application));

    [Fact]
    public void Port_holding_rule_fails_on_a_service_that_holds_a_port_but_spares_a_use_case() =>
        Assert.Equal([Fixtures + ".Application.Ordering.PriceCalculator"],
            Rules.ClassesHoldingAPort(Application, Fixtures + ".Application.", Fixtures + ".Domain."));

    [Theory]
    [InlineData("BlockingReader")]
    [InlineData("BlockingInsideAnAsyncMethod")]
    [InlineData("ResultReader")]
    [InlineData("WaitingReader")]
    [InlineData("WaitingEntry")]
    public void Blocking_rule_fails_on_a_class_that_waits_for_a_task(string type) =>
        Assert.Contains(Fixtures + ".Application.Waiting." + type, Rules.TypesBlockingOnATask(Application));

    [Fact]
    public void Blocking_rule_spares_an_await() =>
        Assert.DoesNotContain(Fixtures + ".Application.Waiting.AwaitingReader", Rules.TypesBlockingOnATask(Application));

    [Fact]
    public void Async_port_rule_fails_on_a_port_without_a_trailing_token_but_spares_one_with_it() =>
        Assert.Equal([Fixtures + ".Application.Reading.IReader.ReadAsync"], Rules.AsyncMethodsWithoutTrailingToken(Application));

    [Fact]
    public void Domain_task_rule_fails_on_a_value_object_that_returns_a_task() =>
        Assert.Contains(Fixtures + ".Domain.Pricing.AsyncPrice", Rules.TypesDependingOnAsync(Domain));

    [Fact]
    public void Domain_task_rule_spares_a_repository_that_returns_a_task() =>
        Assert.DoesNotContain(Fixtures + ".Domain.Pricing.IPriceRepository", Rules.TypesDependingOnAsync(Domain));

    [Fact]
    public void Domain_task_rule_fails_on_a_value_object_that_streams_an_async_enumerable() =>
        Assert.Contains(Fixtures + ".Domain.Pricing.StreamingPrice", Rules.TypesDependingOnAsync(Domain));

    [Theory]
    [InlineData("await Save(CancellationToken.None);")]
    [InlineData("Task Run(CancellationToken cancellationToken = default);")]
    [InlineData("await Save(cancellationToken: default);")]
    [InlineData("var token = new CancellationToken(false);")]
    [InlineData("CancellationToken token = new();")]
    [InlineData("CancellationToken token = new CancellationToken();")]
    public void Token_rule_fails_on_a_defaulted_token(string source) =>
        Assert.True(Rules.DefaultsACancellationToken(source));

    [Fact]
    public void Token_rule_spares_a_passed_token() =>
        Assert.False(Rules.DefaultsACancellationToken("Task Run(CancellationToken cancellationToken);"));

    [Fact]
    public void Shared_rule_fails_on_a_shared_type_that_uses_a_feature() =>
        Assert.Contains(Fixtures + ".Features.Shared.SharedUsingAlpha",
            Rules.SharedUsesNoFeature(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features."));

    [Fact]
    public void Shared_rule_fails_on_a_shared_type_whose_only_dependency_on_a_feature_is_an_implemented_interface() =>
        Assert.Contains(Fixtures + ".Features.Shared.SharedImplementingBetaInterface",
            Rules.SharedUsesNoFeature(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features."));

    [Fact]
    public void Shared_use_case_rule_fails_on_a_use_case_in_shared() =>
        Assert.Equal([Fixtures + ".Features.Shared.SharedUseCase"],
            Rules.UseCasesInShared(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features."));

    [Fact]
    public void Shared_rule_allows_a_shared_type_that_uses_a_feature_through_its_published_namespace() =>
        Assert.DoesNotContain(Fixtures + ".Features.Shared.SharedUsingBetaPublished",
            Rules.SharedUsesNoFeature(new Layer(Here, Fixtures + ".Features"), Fixtures + ".Features.", "Shared", exemptPublished: true));

    /// <summary>
    /// The use cases that take or run another use case: a constructor parameter, a service it is built on, and a use case
    /// that news another one in a method body. The guarded and pipeline fixtures run <c>GuardedUseCase</c> too.
    /// </summary>
    [Fact]
    public void Use_case_rule_fails_on_a_use_case_that_takes_or_news_another_use_case() =>
        Assert.Equal(
            [
                Fixtures + ".Application.ChainingUseCase",
                Fixtures + ".Application.GeneratePipelineExamplesUseCase",
                Fixtures + ".Application.HidingUseCase",
                Fixtures + ".Application.NewingInAMethodUseCase",
                Fixtures + ".Application.ProposeGuardedUseCase",
            ],
            Rules.UseCasesTakingAUseCase(Application).Order(StringComparer.Ordinal));

    [Fact]
    public void Stale_gap_rule_names_a_known_gap_that_no_longer_breaks_the_rule() =>
        Assert.Equal([Fixtures + ".Application.ChainedUseCase"],
            Rules.StaleGaps(gaps => Rules.UseCasesTakingAUseCase(Application, gaps),
                [Fixtures + ".Application.ChainingUseCase", Fixtures + ".Application.ChainedUseCase"]));

    [Fact]
    public void User_rights_rule_fails_on_use_cases_that_trust_the_team_space_they_are_given() =>
        Assert.Equal([Fixtures + ".Application.TrustingListUseCase", Fixtures + ".Application.TrustingUseCase"],
            Rules.UseCasesOfATeamSpaceNotCheckingTheUser(Application, Fixtures + ".Application.SpaceId", Fixtures + ".Application.IUserRights"));

    [Fact]
    public void Changing_rights_rule_fails_on_changes_no_right_is_asked_for_and_spares_those_of_a_worker() =>
        Assert.Equal(
            [Fixtures + ".UserRights.NotingUseCase", Fixtures + ".UserRights.PublishingUseCase", Fixtures + ".UserRights.RenamingUseCase"],
            Rules.ChangingUseCasesNotCheckingTheUser(new Layer(Here, Fixtures + ".UserRights"), Fixtures + ".Application.SpaceId",
                Fixtures + ".Application.IUserRights", Fixtures + ".UserRights.WorkerPass"));

    [Fact]
    public void Parameter_bound_rule_fails_on_a_use_case_with_six_parameters() =>
        Assert.Equal([Fixtures + ".Application.CrowdedUseCase"], Rules.UseCasesOverTheParameterBound(Application, 5));

    [Fact]
    public void Constructor_bound_rule_fails_on_a_class_with_seven_parameters() =>
        Assert.Contains(Fixtures + ".Application.CrowdedService", Rules.ClassesOverTheConstructorBound(Application, 6));

    [Fact]
    public void Constructor_bound_rule_spares_a_positional_record_with_seven_parameters() =>
        Assert.DoesNotContain(Fixtures + ".Application.CrowdedRecord", Rules.ClassesOverTheConstructorBound(Application, 6));

    [Fact]
    public void Constructor_bound_rule_spares_a_data_class_with_seven_string_parameters() =>
        Assert.DoesNotContain(Fixtures + ".Application.CrowdedData", Rules.ClassesOverTheConstructorBound(Application, 6));

    [Fact]
    public void Constructor_bound_rule_spares_a_class_whose_seven_parameter_constructor_is_private() =>
        Assert.DoesNotContain(Fixtures + ".Application.PrivatelyCrowdedService", Rules.ClassesOverTheConstructorBound(Application, 6));

    [Fact]
    public void Guarded_entry_rule_fails_on_a_type_that_runs_the_guarded_use_case_around_its_guard()
    {
        var violations = Rules.UsedOnlyBy([Application], Fixtures + ".Application.GuardedUseCase", Rules.GenerationEntries);

        // The Propose* and the pipeline use cases pass; a class that merely bears the pipeline's old name fails too, and so
        // does a sibling whose name starts with the guarded use case's name.
        Assert.Equal([Fixtures + ".Application.GenerationPipeline", Fixtures + ".Application.GuardedUseCaseHelper",
            Fixtures + ".Application.UnguardedCaller"], violations);
    }

    [Fact]
    public void Reach_rule_fails_on_a_feature_that_reaches_a_port_itself_or_through_another_type() =>
        Assert.Equal(
            [Fixtures + ".Reaching.Feature.UsingAReader", Fixtures + ".Reaching.Feature.UsingThePort"],
            Rules.FeatureReachesNone(new Layer(Here, Fixtures + ".Reaching"), Fixtures + ".Reaching.Feature", Fixtures + ".Reaching.IPrivateRecordsGateway"));

    // ----- Draws and text -----

    [Theory]
    [InlineData("DrawingWithRandom")]
    [InlineData("DrawingWithTheCryptographicGenerator")]
    public void Draw_rule_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.DependsOnNone(Domain, Rules.Draws));

    [Theory]
    [InlineData("PickingAMessage")]
    [InlineData("HoldingACompositeFormat")]
    public void Text_rule_fails_on_a_type_that_depends_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.DependsOnNone(Domain, Rules.TextFormatting));

    [Fact]
    public void Text_rule_fails_on_a_type_that_calls_string_Format() =>
        Assert.Contains(Fixtures + ".Domain.FormattingAText", Rules.CallsNoStringFormat(Domain));

    // ----- Style -----

    [Fact]
    public void Sealed_rule_fails_on_a_class_anyone_can_extend() =>
        Assert.Contains(Fixtures + ".Domain.UnsealedDomainClass", Rules.ClassesAreSealed(Domain));

    [Theory]
    [InlineData("AbbreviatedField")]
    [InlineData("AbbreviatedMethod")]
    [InlineData("OrderMgr")]
    public void Abbreviation_rule_fails_on(string type) =>
        Assert.Contains(Fixtures + ".Domain." + type, Rules.UsesNoAbbreviation(Domain));

    [Fact]
    public void Abbreviation_rule_spares_a_clean_type() =>
        Assert.DoesNotContain(Fixtures + ".Domain.FormattingAText", Rules.UsesNoAbbreviation(Domain));

    // ----- Layout and names -----

    [Fact]
    public void Exceptions_folder_rule_fails_on_an_exception_outside_it()
    {
        using var tree = new SourceTree("Order/OrderRefusedException.cs", "Order/Exceptions/OrderLostException.cs", "Order/Exceptions/Deep/StrayException.cs");

        Assert.Equal(["Order/Exceptions/Deep/StrayException.cs", "Order/OrderRefusedException.cs"], Rules.DomainExceptionsOutsideExceptionsFolder(tree.Root));
    }

    [Fact]
    public void Use_case_folder_rule_fails_on_a_use_case_outside_a_folder_named_after_it()
    {
        using var tree = new SourceTree(
            "Orders/PlaceOrder/PlaceOrderUseCase.cs", "Orders/PlaceOrderUseCase.cs", "Orders/Cancel/CancelOrderUseCase.cs");

        Assert.Equal(["Orders/Cancel/CancelOrderUseCase.cs", "Orders/PlaceOrderUseCase.cs"], Rules.UseCasesOutsideTheirFolder(tree.Root));
    }

    [Fact]
    public void Gateway_rule_fails_on_a_port_implemented_by_an_adapter_that_reads_a_file() =>
        Assert.Equal([Fixtures + ".Application.IFileReading"],
            Rules.OutsidePortsWithoutGatewaySuffix(Infrastructure, Fixtures + ".Application"));

    private sealed class SourceTree : IDisposable
    {
        public SourceTree(params string[] files)
        {
            Root = Directory.CreateTempSubdirectory("foundry-layout").FullName;
            foreach (var file in files)
            {
                var path = Path.Combine(Root, file);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, string.Empty);
            }
        }

        public string Root { get; }

        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
