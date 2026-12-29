using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>The criteria of an API one calls (OpenAPI), what each is worth for the agents and for the humans, and the limits of its status.</summary>
internal static class CallGrid
{
    /// <summary>The least a criterion is worth when a standard or a measure proves it.</summary>
    private const int Proven = 5;

    /// <summary>What a criterion is worth when only a usage or a draft supports it.</summary>
    private const int Usual = 2;

    private static readonly Criterion<DeclaredContract> PermittedValues = Understand("permitted-values", contract => contract.Use.Exchanges.Fields.Precise());
    private static readonly Criterion<DeclaredContract> DescribedFields = Understand("described-fields", contract => contract.Use.Exchanges.Fields.Described());
    private static readonly Criterion<DeclaredContract> DescribedOperations = Understand("described-operations", contract => contract.Wording.Operations.Described());
    private static readonly Criterion<DeclaredContract> ConformingExamples = Understand("conforming-examples", contract => contract.Use.Exchanges.Contents.Exemplified());
    private static readonly Criterion<DeclaredContract> UniqueIdentifiers = Understand("unique-identifiers", contract => contract.Wording.Operations.Identified());
    private static readonly Criterion<DeclaredContract> Presentation = Understand("presentation", contract => contract.Wording.Presentation.Told());

    private static readonly Criterion<DeclaredContract> DescribedSuccess = Call("described-success", operations => operations.TellSuccess());
    private static readonly Criterion<DeclaredContract> CompleteAddress = new(new("complete-address", CriterionFamily.Call), contract => contract.Use.Calls.Entry.Servers.Complete());
    private static readonly Criterion<DeclaredContract> MethodsAsDefined = Call("methods-as-defined", operations => operations.KeepToTheirMethod());
    private static readonly Criterion<DeclaredContract> PathsWithoutVerb = Call("paths-without-verb", operations => operations.NameResources());

    private static readonly Criterion<DeclaredContract> DeclaredErrors = Recover("declared-errors", operations => operations.TellExpectedErrors());
    private static readonly Criterion<DeclaredContract> StableErrors = Recover("stable-errors", operations => operations.KeepErrorsStable());
    private static readonly Criterion<DeclaredContract> IdempotentCreations = Recover("idempotent-creations", operations => operations.AllowRetries());
    private static readonly Criterion<DeclaredContract> CallLimit = Recover("call-limit", operations => operations.TellTheirLimit());
    private static readonly Criterion<DeclaredContract> FollowedWork = Recover("followed-work", operations => operations.LetFollow());

    private static readonly Criterion<DeclaredContract> DeclaredAccess = new(new("declared-access", CriterionFamily.Secure), contract => contract.Use.Calls.Operations.TellTheirAccess());
    private static readonly Criterion<DeclaredContract> SafeAccess = new(new("safe-access", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Schemes.Safe());
    private static readonly Criterion<DeclaredContract> PreciseRights = new(new("precise-rights", CriterionFamily.Secure), contract => contract.Use.Calls.Operations.NameTheirRight());
    private static readonly Criterion<DeclaredContract> EncryptedCalls = new(new("encrypted-calls", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Servers.Protected());

    private static readonly Criterion<DeclaredContract> AnnouncedEnd = new(new("announced-end", CriterionFamily.Follow), contract => contract.Use.Calls.Operations.AnnounceTheirEnd());

    private static readonly Criterion<DeclaredContract> StandardSchemas = Understand("standard-schemas", contract => contract.Wording.Presentation.Gives(ContractExtra.StandardSchemas));
    private static readonly Criterion<DeclaredContract> ExplainedOperations = Understand("explained-operations", contract => contract.Wording.Operations.Explained());
    private static readonly Criterion<DeclaredContract> ConsistentNames = Understand("consistent-names", contract => contract.Use.Exchanges.Fields.NamedAlike());
    private static readonly Criterion<DeclaredContract> WrittenDates = Understand("written-dates", contract => contract.Use.Exchanges.Fields.Dated());
    private static readonly Criterion<DeclaredContract> GroupedOperations = Understand("grouped-operations", contract => contract.Wording.Operations.Grouped());
    private static readonly Criterion<DeclaredContract> Guide = Understand("guide", contract => contract.Wording.Presentation.Gives(ContractExtra.Guide));

    private static readonly Criterion<DeclaredContract> AgentCard = Understand("agent-card", contract => contract.Wording.Presentation.PresentsItsAgent());

    private static readonly Criterion<DeclaredContract> LinkedOperations = Call("linked-operations", operations => operations.LinkToOthers());
    private static readonly Criterion<DeclaredContract> PagedLists = Call("paged-lists", operations => operations.PageTheirLists());
    private static readonly Criterion<DeclaredContract> OneWayToPage = Call("one-way-to-page", operations => operations.PageAlike());
    private static readonly Criterion<DeclaredContract> DescribedServers = new(new("described-servers", CriterionFamily.Call), contract => contract.Use.Calls.Entry.Servers.Described());

    private static readonly Criterion<DeclaredContract> DeclaredDuplicates = Recover("declared-duplicates", operations => operations.TellDuplicates());
    private static readonly Criterion<DeclaredContract> RetryDelay = Recover("retry-delay", operations => operations.TellWhenToRetry());
    private static readonly Criterion<DeclaredContract> CallPace = Recover("call-pace", operations => operations.TellThePace());

    private static readonly Criterion<DeclaredContract> ActingForAPerson = new(new("acting-for-a-person", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Schemes.ActForAPerson());
    private static readonly Criterion<DeclaredContract> ProtectedChanges = Secure("protected-changes", operations => operations.ProtectFromOverwriting());
    private static readonly Criterion<DeclaredContract> DryRun = Secure("dry-run", operations => operations.AllowADryRun());
    private static readonly Criterion<DeclaredContract> ReversibleActions = Secure("reversible-actions", operations => operations.CanBeUndone());
    private static readonly Criterion<DeclaredContract> ExplainedAccess = new(new("explained-access", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Schemes.Explained());

    private static readonly Criterion<DeclaredContract> Events = new(new("events", CriterionFamily.Follow), contract => contract.Wording.Presentation.SendsEvents(contract.Use.Calls.Operations.WorkOn()));
    private static readonly Criterion<DeclaredContract> Contact = new(new("contact", CriterionFamily.Follow), contract => contract.Wording.Presentation.Gives(ContractExtra.Contact));
    private static readonly Criterion<DeclaredContract> Terms = new(new("terms-of-use", CriterionFamily.Follow), contract => contract.Wording.Presentation.Gives(ContractExtra.Terms));

    private static readonly GridLimit ClearHttp = new(new(EncryptedCalls.Name.Code, ReadinessLevel.Basic), contract => !contract.On(EncryptedCalls.Name).Share.IsWhole());

    private static readonly AudienceGrid Agents = new(
    [
        new(PermittedValues.Name, 15),
        new(DescribedFields.Name, 15),
        new(DescribedOperations.Name, 10),
        new(ConformingExamples.Name, 10),
        new(UniqueIdentifiers.Name, 5),
        new(DescribedSuccess.Name, 10),
        new(CompleteAddress.Name, 5),
        new(MethodsAsDefined.Name, 5),
        new(DeclaredErrors.Name, 10),
        new(StableErrors.Name, 10),
        new(IdempotentCreations.Name, 5),
        new(CallLimit.Name, 5),
        new(FollowedWork.Name, 5),
        new(DeclaredAccess.Name, 10),
        new(SafeAccess.Name, 5),
        new(PreciseRights.Name, 5),
        new(EncryptedCalls.Name, 5),
        new(AnnouncedEnd.Name, 5),
        new(StandardSchemas.Name, Proven),
        new(ExplainedOperations.Name, Proven),
        new(LinkedOperations.Name, Proven),
        new(PagedLists.Name, Usual),
        new(DeclaredDuplicates.Name, Proven),
        new(RetryDelay.Name, Proven),
        new(CallPace.Name, Usual),
        new(ActingForAPerson.Name, Proven),
        new(ProtectedChanges.Name, Proven),
        new(DryRun.Name, Usual),
        new(ReversibleActions.Name, Usual),
        new(Events.Name, Proven),
        new(WrittenDates.Name, Proven),
        new(OneWayToPage.Name, Usual),
        new(AgentCard.Name, Usual),
    ],
    [GridLimit.BrokenReference, ClearHttp, UnlessWhole(IdempotentCreations), UnlessHalf(StableErrors)]);

    private static readonly AudienceGrid Humans = new(
    [
        new(ConformingExamples.Name, 20),
        new(DescribedOperations.Name, 15),
        new(DescribedFields.Name, 15),
        new(Presentation.Name, 10),
        new(DescribedSuccess.Name, 10),
        new(PathsWithoutVerb.Name, 10),
        new(MethodsAsDefined.Name, 5),
        new(DeclaredErrors.Name, 10),
        new(DeclaredAccess.Name, 10),
        new(AnnouncedEnd.Name, 5),
        new(ExplainedOperations.Name, Proven),
        new(ConsistentNames.Name, Usual),
        new(GroupedOperations.Name, Usual),
        new(Guide.Name, Usual),
        new(DescribedServers.Name, Usual),
        new(DeclaredDuplicates.Name, Proven),
        new(ExplainedAccess.Name, Usual),
        new(Contact.Name, Usual),
        new(Terms.Name, Usual),
        new(WrittenDates.Name, Proven),
        new(OneWayToPage.Name, Usual),
    ],
    [GridLimit.BrokenReference, ClearHttp, UnlessWhole(DescribedOperations), UnlessHalf(ConformingExamples)]);

    /// <summary>What each of its versions added before the events had their grid, the first one first.</summary>
    internal static readonly IReadOnlyList<IReadOnlyList<string>> Added =
    [
        Codes(PermittedValues, DescribedFields, DescribedOperations, ConformingExamples, UniqueIdentifiers, Presentation),
        [
            .. Codes(DescribedSuccess, CompleteAddress, MethodsAsDefined, PathsWithoutVerb, DeclaredErrors, StableErrors, IdempotentCreations, CallLimit, FollowedWork),
            .. Codes(DeclaredAccess, SafeAccess, PreciseRights, EncryptedCalls, AnnouncedEnd),
        ],
        [], // What was then a bonus is counted since the fifth.
        [], // The same criteria: every contract is scored again to keep more of its places to correct.
        [
            .. Codes(StandardSchemas, ExplainedOperations, ConsistentNames, GroupedOperations, Guide, LinkedOperations, PagedLists, DescribedServers),
            .. Codes(DeclaredDuplicates, RetryDelay, CallPace, ActingForAPerson, ProtectedChanges, DryRun, ReversibleActions, ExplainedAccess, Events, Contact, Terms),
        ],
    ];

    /// <summary>What it added once the events had their grid.</summary>
    internal static readonly IReadOnlyList<string> AddedAfterTheEvents = Codes(WrittenDates, OneWayToPage);

    /// <summary>What it added once the score told what is too heavy for an agent.</summary>
    internal static readonly IReadOnlyList<string> AddedForTheAgents = Codes(AgentCard);

    internal static readonly Grid<DeclaredContract> Grid = new(
    [
        PermittedValues, DescribedFields, DescribedOperations, ConformingExamples, UniqueIdentifiers, Presentation, DescribedSuccess, CompleteAddress,
        MethodsAsDefined, PathsWithoutVerb, DeclaredErrors, StableErrors, IdempotentCreations, CallLimit, FollowedWork, DeclaredAccess, SafeAccess,
        PreciseRights, EncryptedCalls, AnnouncedEnd, StandardSchemas, ExplainedOperations, ConsistentNames, GroupedOperations, Guide, LinkedOperations,
        PagedLists, DescribedServers, DeclaredDuplicates, RetryDelay, CallPace, ActingForAPerson, ProtectedChanges, DryRun, ReversibleActions,
        ExplainedAccess, Events, Contact, Terms, WrittenDates, OneWayToPage, AgentCard,
    ],
    new(Agents, Humans));

    private static IReadOnlyList<string> Codes(params Criterion<DeclaredContract>[] criteria) => [.. criteria.Select(criterion => criterion.Name.Code)];

    private static Criterion<DeclaredContract> Understand(string code, Func<DeclaredContract, Judgement> judge) => new(new(code, CriterionFamily.Understand), judge);

    private static Criterion<DeclaredContract> Call(string code, Func<CallableOperations, Judgement> judge) => new(new(code, CriterionFamily.Call), contract => judge(contract.Use.Calls.Operations));

    private static Criterion<DeclaredContract> Recover(string code, Func<CallableOperations, Judgement> judge) => new(new(code, CriterionFamily.Recover), contract => judge(contract.Use.Calls.Operations));

    private static Criterion<DeclaredContract> Secure(string code, Func<CallableOperations, Judgement> judge) => new(new(code, CriterionFamily.Secure), contract => judge(contract.Use.Calls.Operations));

    /// <summary>The best level asks this criterion of every subject the contract holds.</summary>
    private static GridLimit UnlessWhole(Criterion<DeclaredContract> criterion) =>
        new(new(criterion.Name.Code, ReadinessLevel.Ready), contract => !contract.On(criterion.Name).Share.IsWhole());

    /// <summary>The best level asks this criterion of half of the subjects the contract holds.</summary>
    private static GridLimit UnlessHalf(Criterion<DeclaredContract> criterion) =>
        new(new(criterion.Name.Code, ReadinessLevel.Ready), contract => !contract.On(criterion.Name).Share.IsHalf());
}
