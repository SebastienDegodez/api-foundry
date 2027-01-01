using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Api.Access;
using Foundry.Api.Catalogue;
using Foundry.Api.ContractAudits;
using Foundry.Api.Design;
using Foundry.Api.Settings;
using Foundry.Api.Proposals;
using Foundry.Api.TeamSpace;
using Foundry.Api.Traffic;
using Foundry.Api.Workflows;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractScores;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.Proposal;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Shared;

/// <summary>
/// The JSON of the HTTP API, generated at build time (Native AOT, no reflection): the field names of the HTTP API
/// contract (camel case), nulls written, and the text as it is (neither accents nor quotes escaped).
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Refusal))]
[JsonSerializable(typeof(CatalogueView))]
[JsonSerializable(typeof(ApiChangesView))]
[JsonSerializable(typeof(ConsumerNoticesView))]
[JsonSerializable(typeof(ApiSubscriptionsView))]
[JsonSerializable(typeof(SubscriptionInput))]
[JsonSerializable(typeof(ApiOperationView))]
[JsonSerializable(typeof(EventChannelView))]
[JsonSerializable(typeof(GraphQlOperationsView))]
[JsonSerializable(typeof(GraphQlOperationView))]
[JsonSerializable(typeof(GrpcMethodsView))]
[JsonSerializable(typeof(GrpcMethodView))]
[JsonSerializable(typeof(MockAnswerViewModel))]
[JsonSerializable(typeof(TrialChangesRequest))]
[JsonSerializable(typeof(TrialChangesRequest.Parameter), TypeInfoPropertyName = "TrialChangesParameter")]
[JsonSerializable(typeof(MigrationGuidesReviewViewModel))]
[JsonSerializable(typeof(MigrationGuidesReviewPageView))]
[JsonSerializable(typeof(PublishedMigrationGuidesPageView))]
[JsonSerializable(typeof(MigrationGuideAcceptance))]
[JsonSerializable(typeof(ApiCalendarViewModel))]
[JsonSerializable(typeof(PartnerOpeningsView))]
[JsonSerializable(typeof(PartnerMocksView))]
[JsonSerializable(typeof(SandboxRepositoryViewModel))]
[JsonSerializable(typeof(SandboxRepositoryGift))]
[JsonSerializable(typeof(TeamPartnerDecisionsView))]
[JsonSerializable(typeof(PartnerCompaniesViewModel))]
[JsonSerializable(typeof(PartnerCompanyImportedView))]
[JsonSerializable(typeof(PartnerCompanyBody))]
[JsonSerializable(typeof(PartnerCompanyFormBody))]
[JsonSerializable(typeof(PartnerPortalView))]
[JsonSerializable(typeof(PartnerCatalogueViewModel))]
[JsonSerializable(typeof(PartnerClientGeneratorView))]
[JsonSerializable(typeof(PartnerApiViewModel))]
[JsonSerializable(typeof(PartnerChangesPageView))]
[JsonSerializable(typeof(PartnerApiPageViewModel))]
[JsonSerializable(typeof(PartnerOperationViewModel))]
[JsonSerializable(typeof(MaskablePartsViewModel))]
[JsonSerializable(typeof(PartnerSearchView))]
[JsonSerializable(typeof(PartnerMaskBody))]
[JsonSerializable(typeof(TeamMigrationsViewModel))]
[JsonSerializable(typeof(ServiceEndAnnouncementBody))]
[JsonSerializable(typeof(ApiVisibilityViewModel))]
[JsonSerializable(typeof(ContractTextView))]
[JsonSerializable(typeof(ContractScoreViewModel))]
[JsonSerializable(typeof(ContractScoresViewModel))]
[JsonSerializable(typeof(AgentFindingsViewModel))]
[JsonSerializable(typeof(AgentContractScoreView))]
[JsonSerializable(typeof(AgentContractAppraisalView))]
[JsonSerializable(typeof(AgentContractBody))]
[JsonSerializable(typeof(ContributionViewModel))]
[JsonSerializable(typeof(ApiGuidesView))]
[JsonSerializable(typeof(ApiAgentCardView))]
[JsonSerializable(typeof(ApiGuideView))]
[JsonSerializable(typeof(ScoringViewModel))]
[JsonSerializable(typeof(VisibilityBody))]
[JsonSerializable(typeof(ApiRecetteViewModel))]
[JsonSerializable(typeof(RecetteBody))]
[JsonSerializable(typeof(TeamSpacesViewModel))]
[JsonSerializable(typeof(MyTeamSpacesViewModel))]
[JsonSerializable(typeof(SpaceRolesViewModel))]
[JsonSerializable(typeof(PersonalTokensPageView))]
[JsonSerializable(typeof(IssuedTokensPageView))]
[JsonSerializable(typeof(TokenPolicyJournalViewModel))]
[JsonSerializable(typeof(TokenPolicyBody))]
[JsonSerializable(typeof(PersonalTokenBody))]
[JsonSerializable(typeof(CreatedPersonalTokenView))]
[JsonSerializable(typeof(SpaceRoleBody))]
[JsonSerializable(typeof(JoinableSpacesViewModel))]
[JsonSerializable(typeof(JoinRequestsViewModel))]
[JsonSerializable(typeof(JoinRequestBody))]
[JsonSerializable(typeof(WaitingAgentsViewModel))]
[JsonSerializable(typeof(AgentConnectionBody))]
[JsonSerializable(typeof(AgentRefusalBody))]
[JsonSerializable(typeof(ConnectedAgentsPageView))]
[JsonSerializable(typeof(AgentRightsBody))]
[JsonSerializable(typeof(AgentAdministrationBody))]
[JsonSerializable(typeof(AgentHistoryPageView))]
[JsonSerializable(typeof(AgentSignInView))]
[JsonSerializable(typeof(JoinAcceptanceBody))]
[JsonSerializable(typeof(IdentityProviderViewModel))]
[JsonSerializable(typeof(TrustedForgesViewModel))]
[JsonSerializable(typeof(ForgeOrganisationBody))]
[JsonSerializable(typeof(TrustedPipelinesViewModel))]
[JsonSerializable(typeof(TrustedPipelineBody))]
[JsonSerializable(typeof(TeamSpaceBody))]
[JsonSerializable(typeof(ArchivedSpaceBody))]
[JsonSerializable(typeof(ArchivedSpacesViewModel))]
[JsonSerializable(typeof(RestoredSpaceBody))]
[JsonSerializable(typeof(TeamSpaceNameBody))]
[JsonSerializable(typeof(SpaceRepositoriesViewModel))]
[JsonSerializable(typeof(SpaceRepositoryBody))]
[JsonSerializable(typeof(ApiAssignmentsViewModel))]
[JsonSerializable(typeof(ApiAssignmentBody))]
[JsonSerializable(typeof(ConfirmedBody))]
[JsonSerializable(typeof(ApiClaimsViewModel))]
[JsonSerializable(typeof(OtherTeamClaimsViewModel))]
[JsonSerializable(typeof(OtherTeamValidationViewModel))]
[JsonSerializable(typeof(OtherTeamValidationBody))]
[JsonSerializable(typeof(ApiClaimViewModel))]
[JsonSerializable(typeof(ClosedApiClaimsViewModel))]
[JsonSerializable(typeof(ApiClaimBody))]
[JsonSerializable(typeof(DeletedApisViewModel))]
[JsonSerializable(typeof(ApiDeletionBody))]
[JsonSerializable(typeof(ApiRightsViewModel))]
[JsonSerializable(typeof(ExplainedApiRightsViewModel))]
[JsonSerializable(typeof(ApiRightBody))]
[JsonSerializable(typeof(CatalogueSearchView))]
[JsonSerializable(typeof(AgentConnectionView))]
[JsonSerializable(typeof(Foundry.Api.Security.SignedInPerson))]
[JsonSerializable(typeof(ProposedContractPageView))]
[JsonSerializable(typeof(ClientContractView))]
[JsonSerializable(typeof(ClientGeneratorViewModel))]
[JsonSerializable(typeof(SdkRepositoriesView))]
[JsonSerializable(typeof(SdkRepositoryGift))]
[JsonSerializable(typeof(SdkContractViewModel))]
[JsonSerializable(typeof(UiMessages))]
[JsonSerializable(typeof(AlgorithmListViewModel))]
[JsonSerializable(typeof(ContractView))]
[JsonSerializable(typeof(IReadOnlyList<ImportedApiView>))]
[JsonSerializable(typeof(ContractSourceListViewModel))]
[JsonSerializable(typeof(MicrocksConnectionView))]
[JsonSerializable(typeof(StorageConnectionView))]
[JsonSerializable(typeof(TrafficView))]
[JsonSerializable(typeof(IReadOnlyList<ObservedExchange>))]
[JsonSerializable(typeof(ProposalView))]
[JsonSerializable(typeof(ScenarioProposalView))]
[JsonSerializable(typeof(CancellationView))]
[JsonSerializable(typeof(DeliveryPreviewView))]
[JsonSerializable(typeof(DeliveryVerdictView))]
[JsonSerializable(typeof(PullRequestDescriptionView))]
[JsonSerializable(typeof(OpenedPullRequestView))]
[JsonSerializable(typeof(AutomaticMergeView))]
[JsonSerializable(typeof(CoverageView))]
[JsonSerializable(typeof(DecisionHistoryView))]
[JsonSerializable(typeof(DeliveredExamplesView))]
[JsonSerializable(typeof(ProposedContractListView))]
[JsonSerializable(typeof(ContractEvolutionRequest))]
[JsonSerializable(typeof(ProposedEvolutionView))]
[JsonSerializable(typeof(ContractEvolutionListView))]
[JsonSerializable(typeof(SentEvolutionListView))]
[JsonSerializable(typeof(ProposedContractView))]
[JsonSerializable(typeof(ProposedContractRejection))]
[JsonSerializable(typeof(OpenProposalsSummary))]
[JsonSerializable(typeof(ItemDecision))]
[JsonSerializable(typeof(ItemCorrection))]
[JsonSerializable(typeof(PullRequestTextInput))]
[JsonSerializable(typeof(PullRequestTarget))]
// EP-014-S02: the team space.
[JsonSerializable(typeof(TeamSettingsViewModel))]
[JsonSerializable(typeof(ListDictionariesViewModel))]
[JsonSerializable(typeof(SetupPage))]
[JsonSerializable(typeof(SetupChoices))]
[JsonSerializable(typeof(FoundContractsViewModel))]
[JsonSerializable(typeof(TeamFolderOverviewViewModel))]
[JsonSerializable(typeof(SpaceSettingsViewModel))]
[JsonSerializable(typeof(TeamFolderChangeView))]
[JsonSerializable(typeof(TeamFolderPullRequestView))]
[JsonSerializable(typeof(DictionaryInput))]
[JsonSerializable(typeof(ThresholdInput))]
[JsonSerializable(typeof(MemoryInput))]
[JsonSerializable(typeof(SettingsInput))]
[JsonSerializable(typeof(FieldValueInput))]
[JsonSerializable(typeof(TeamMemoryOverviewViewModel))]
[JsonSerializable(typeof(TeamContextViewModel))]
[JsonSerializable(typeof(TeamSkillListViewModel))]
[JsonSerializable(typeof(DictionaryProposalListViewModel))]
[JsonSerializable(typeof(EditedValueInput))]
[JsonSerializable(typeof(ConformanceView))]
// EP-014-S05: the contract audits, their correction and the contract changes.
[JsonSerializable(typeof(AuditOverviewView))]
[JsonSerializable(typeof(AuditOverviewPageView))]
[JsonSerializable(typeof(AuditRuleListViewModel))]
[JsonSerializable(typeof(ContractAuditView))]
[JsonSerializable(typeof(ContractCorrectionPreviewView))]
[JsonSerializable(typeof(ContractChangesView))]
// EP-014-S06: the traffic.
[JsonSerializable(typeof(TrafficFlowBindingsViewModel))]
[JsonSerializable(typeof(TrafficCandidatesView))]
[JsonSerializable(typeof(CandidatesRequest))]
[JsonSerializable(typeof(TrafficContractPreviewView))]
[JsonSerializable(typeof(TrafficWorkflowsPreview))]
[JsonSerializable(typeof(HarImportView))]
[JsonSerializable(typeof(FieldDivergenceListViewModel))]
[JsonSerializable(typeof(FollowUpsView))]
[JsonSerializable(typeof(FollowUpView))]
[JsonSerializable(typeof(DivergenceDecisionRequest))]
[JsonSerializable(typeof(MicrocksTestProposalViewModel))]
[JsonSerializable(typeof(ContractUpdatePreviewView))]
[JsonSerializable(typeof(PathPatternsView))]
[JsonSerializable(typeof(PathPatternRequest))]
[JsonSerializable(typeof(ContractCoverageViewModel))]
[JsonSerializable(typeof(TrafficCountsViewModel))]
// EP-014-S03: the AI engines and their administration, the scenario file check, the workflows from scenarios, the
// examples of an existing Arazzo.
[JsonSerializable(typeof(AiEnginesView))]
[JsonSerializable(typeof(AiProvidersView))]
[JsonSerializable(typeof(AiUsageView))]
[JsonSerializable(typeof(ScenarioFileView))]
[JsonSerializable(typeof(ScenarioWorkflowsPreview))]
[JsonSerializable(typeof(ArazzoExamplesView))]
// Nested types named as others of the API: their type infos named apart.
[JsonSerializable(typeof(ConsolidatedContractViewModel.OperationView), TypeInfoPropertyName = "ConsolidatedOperationView")]
[JsonSerializable(typeof(IReadOnlyList<ConsolidatedContractViewModel.OperationView>), TypeInfoPropertyName = "ConsolidatedOperationViews")]
[JsonSerializable(typeof(ConsolidatedContractViewModel.UnreadView), TypeInfoPropertyName = "ConsolidatedUnreadView")]
[JsonSerializable(typeof(IReadOnlyList<ConsolidatedContractViewModel.UnreadView>), TypeInfoPropertyName = "ConsolidatedUnreadViews")]
[JsonSerializable(typeof(FieldDivergenceListViewModel.ValueView), TypeInfoPropertyName = "DivergenceValueView")]
internal sealed partial class FoundryJsonContext : JsonSerializerContext;

internal static class FoundryJson
{
    public static IServiceCollection AddFoundryJson(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
        {
            // A field given twice has no single value: refused, rather than read one way here and another elsewhere.
            options.SerializerOptions.AllowDuplicateProperties = false;
            options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            options.SerializerOptions.TypeInfoResolverChain.Insert(0, FoundryJsonContext.Default);
            // An enum is written by its constant's name: ALWAYS_ON.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<AlgorithmListViewModel.AlgorithmState>(JsonNamingPolicy.SnakeCaseUpper));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<AlgorithmListViewModel.IgnoredReason>(JsonNamingPolicy.SnakeCaseUpper));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<DeliveryPreviewViewModel.LineKind>(JsonNamingPolicy.SnakeCaseUpper));
            // The visibility of an API, as the body of its choice writes it: internal, public, private.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<ApiVisibility>(JsonNamingPolicy.CamelCase));
            // How the mock of a partner stands, and the workflow of the sandbox repository: awaitingWorkflow, toMerge.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<EvolutionState>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<PartnerMockStanding>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<SandboxWorkflowStanding>(JsonNamingPolicy.CamelCase));
            // What Foundry knows of a channel of an Events API: read, awaited, unreadable, undescribed, tooLarge.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<ChannelReading>(JsonNamingPolicy.CamelCase));
            // What Foundry knows of an operation of a GraphQL API: read, awaited, unreadable, undescribed, tooLarge, unserved.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GraphQlReading>(JsonNamingPolicy.CamelCase));
            // What Foundry knows of a method of a gRPC service: read, awaited, unreadable, undescribed, tooLarge.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GrpcReading>(JsonNamingPolicy.CamelCase));
            // What its mock does of the streams (whole, oneReceived, oneSent, oneEachWay), how many times a message gives a field (singular, optional, required, repeated, map, oneOf), and what Foundry knows of its type (scalar, message, enumeration, wellKnown, missing).
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GrpcServing>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GrpcLabel>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GrpcTypeKind>(JsonNamingPolicy.CamelCase));
            // How the mock of an operation of a GraphQL API chooses its answer (arguments, first, rule), and what it answers to the call of an example (itself, another, nothing, untold).
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GraphQlDispatch>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GraphQlAnswered>(JsonNamingPolicy.CamelCase));
            // How the mock of a method of a gRPC service chooses its answer (fields, same, untold), and what it answers to the call of an example (itself, another, failed, unsent, untold).
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GrpcDispatch>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<GrpcAnswered>(JsonNamingPolicy.CamelCase));
            // Whether Microcks sends the messages of a channel, else why not: sent, noComponent, stopped, intervalNotServed, onRequest, noExample, noProtocol.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<EventMockStanding>(JsonNamingPolicy.CamelCase));
            // The role of a group in a team space, as the body that gives it writes it: reader, contributor, administrator.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<SpaceRole>(JsonNamingPolicy.CamelCase));
            // Where a request to join a team space stands: waiting, refused.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<JoinStanding>(JsonNamingPolicy.CamelCase));
            // How the last claim of a team space on an API stands: waiting, refused, validated, closedAsYours, closedElsewhere.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<ApiClaimOutcome>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<ApiRight>(JsonNamingPolicy.CamelCase));
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<RoleHolderKind>(JsonNamingPolicy.CamelCase));
            // How far Kiota has brought a language: experimental, preview, stable.
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<ClientMaturity>(JsonNamingPolicy.CamelCase));
        });
}
