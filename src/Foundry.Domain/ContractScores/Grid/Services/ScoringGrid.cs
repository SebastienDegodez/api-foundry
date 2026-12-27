using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// The grid every contract is scored with: one for the whole instance, no team changes it. Each criterion, its reason and its
/// proof are in <c>docs/domain/event-model/contract-score/grid.md</c>. A change of a criterion or of its worth takes a new
/// <see cref="Version"/>, so that every contract is scored again.
/// </summary>
public static class ScoringGrid
{
    /// <summary>The version of the grid a score is kept with.</summary>
    public const int Version = 5;

    /// <summary>The least a criterion is worth when a standard or a measure proves it.</summary>
    private const int Proven = 5;

    /// <summary>What a criterion is worth when only a usage or a draft supports it.</summary>
    private const int Usual = 2;

    private static readonly Criterion PermittedValues = Understand("permitted-values", contract => contract.Use.Exchanges.Fields.Precise());
    private static readonly Criterion DescribedFields = Understand("described-fields", contract => contract.Use.Exchanges.Fields.Described());
    private static readonly Criterion DescribedOperations = Understand("described-operations", contract => contract.Wording.Operations.Described());
    private static readonly Criterion ConformingExamples = Understand("conforming-examples", contract => contract.Use.Exchanges.Contents.Exemplified());
    private static readonly Criterion UniqueIdentifiers = Understand("unique-identifiers", contract => contract.Wording.Operations.Identified());
    private static readonly Criterion Presentation = Understand("presentation", contract => contract.Wording.Presentation.Told());

    private static readonly Criterion DescribedSuccess = Call("described-success", operations => operations.TellSuccess());
    private static readonly Criterion CompleteAddress = new(new("complete-address", CriterionFamily.Call), contract => contract.Use.Calls.Entry.Servers.Complete());
    private static readonly Criterion MethodsAsDefined = Call("methods-as-defined", operations => operations.KeepToTheirMethod());
    private static readonly Criterion PathsWithoutVerb = Call("paths-without-verb", operations => operations.NameResources());

    private static readonly Criterion DeclaredErrors = Recover("declared-errors", operations => operations.TellExpectedErrors());
    private static readonly Criterion StableErrors = Recover("stable-errors", operations => operations.KeepErrorsStable());
    private static readonly Criterion IdempotentCreations = Recover("idempotent-creations", operations => operations.AllowRetries());
    private static readonly Criterion CallLimit = Recover("call-limit", operations => operations.TellTheirLimit());
    private static readonly Criterion FollowedWork = Recover("followed-work", operations => operations.LetFollow());

    private static readonly Criterion DeclaredAccess = new(new("declared-access", CriterionFamily.Secure), contract => contract.Use.Calls.Operations.TellTheirAccess());
    private static readonly Criterion SafeAccess = new(new("safe-access", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Schemes.Safe());
    private static readonly Criterion PreciseRights = new(new("precise-rights", CriterionFamily.Secure), contract => contract.Use.Calls.Operations.NameTheirRight());
    private static readonly Criterion EncryptedCalls = new(new("encrypted-calls", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Servers.Protected());

    private static readonly Criterion AnnouncedEnd = new(new("announced-end", CriterionFamily.Follow), contract => contract.Use.Calls.Operations.AnnounceTheirEnd());

    private static readonly Criterion StandardSchemas = Understand("standard-schemas", contract => contract.Wording.Presentation.Gives(ContractExtra.StandardSchemas));
    private static readonly Criterion ExplainedOperations = Understand("explained-operations", contract => contract.Wording.Operations.Explained());
    private static readonly Criterion ConsistentNames = Understand("consistent-names", contract => contract.Use.Exchanges.Fields.NamedAlike());
    private static readonly Criterion GroupedOperations = Understand("grouped-operations", contract => contract.Wording.Operations.Grouped());
    private static readonly Criterion Guide = Understand("guide", contract => contract.Wording.Presentation.Gives(ContractExtra.Guide));

    private static readonly Criterion LinkedOperations = Call("linked-operations", operations => operations.LinkToOthers());
    private static readonly Criterion PagedLists = Call("paged-lists", operations => operations.PageTheirLists());
    private static readonly Criterion DescribedServers = new(new("described-servers", CriterionFamily.Call), contract => contract.Use.Calls.Entry.Servers.Described());

    private static readonly Criterion DeclaredDuplicates = Recover("declared-duplicates", operations => operations.TellDuplicates());
    private static readonly Criterion RetryDelay = Recover("retry-delay", operations => operations.TellWhenToRetry());
    private static readonly Criterion CallPace = Recover("call-pace", operations => operations.TellThePace());

    private static readonly Criterion ActingForAPerson = new(new("acting-for-a-person", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Schemes.ActForAPerson());
    private static readonly Criterion ProtectedChanges = Secure("protected-changes", operations => operations.ProtectFromOverwriting());
    private static readonly Criterion DryRun = Secure("dry-run", operations => operations.AllowADryRun());
    private static readonly Criterion ReversibleActions = Secure("reversible-actions", operations => operations.CanBeUndone());
    private static readonly Criterion ExplainedAccess = new(new("explained-access", CriterionFamily.Secure), contract => contract.Use.Calls.Entry.Schemes.Explained());

    private static readonly Criterion Events = new(new("events", CriterionFamily.Follow), contract => contract.Wording.Presentation.SendsEvents(contract.Use.Calls.Operations.WorkOn()));
    private static readonly Criterion Contact = new(new("contact", CriterionFamily.Follow), contract => contract.Wording.Presentation.Gives(ContractExtra.Contact));
    private static readonly Criterion Terms = new(new("terms-of-use", CriterionFamily.Follow), contract => contract.Wording.Presentation.Gives(ContractExtra.Terms));

    private static readonly GridLimit BrokenReference = new(new("broken-reference", ReadinessLevel.NotReady), contract => contract.HasBrokenReference);
    private static readonly GridLimit ClearHttp = new(new(EncryptedCalls.Name.Code, ReadinessLevel.Basic), contract => !contract.On(EncryptedCalls).Share.IsWhole());

    private static readonly AudienceGrid Agents = new(
    [
        new(PermittedValues, 15),
        new(DescribedFields, 15),
        new(DescribedOperations, 10),
        new(ConformingExamples, 10),
        new(UniqueIdentifiers, 5),
        new(DescribedSuccess, 10),
        new(CompleteAddress, 5),
        new(MethodsAsDefined, 5),
        new(DeclaredErrors, 10),
        new(StableErrors, 10),
        new(IdempotentCreations, 5),
        new(CallLimit, 5),
        new(FollowedWork, 5),
        new(DeclaredAccess, 10),
        new(SafeAccess, 5),
        new(PreciseRights, 5),
        new(EncryptedCalls, 5),
        new(AnnouncedEnd, 5),
        new(StandardSchemas, Proven),
        new(ExplainedOperations, Proven),
        new(LinkedOperations, Proven),
        new(PagedLists, Usual),
        new(DeclaredDuplicates, Proven),
        new(RetryDelay, Proven),
        new(CallPace, Usual),
        new(ActingForAPerson, Proven),
        new(ProtectedChanges, Proven),
        new(DryRun, Usual),
        new(ReversibleActions, Usual),
        new(Events, Proven),
    ],
    [BrokenReference, ClearHttp, UnlessWhole(IdempotentCreations), UnlessHalf(StableErrors)]);

    private static readonly AudienceGrid Humans = new(
    [
        new(ConformingExamples, 20),
        new(DescribedOperations, 15),
        new(DescribedFields, 15),
        new(Presentation, 10),
        new(DescribedSuccess, 10),
        new(PathsWithoutVerb, 10),
        new(MethodsAsDefined, 5),
        new(DeclaredErrors, 10),
        new(DeclaredAccess, 10),
        new(AnnouncedEnd, 5),
        new(ExplainedOperations, Proven),
        new(ConsistentNames, Usual),
        new(GroupedOperations, Usual),
        new(Guide, Usual),
        new(DescribedServers, Usual),
        new(DeclaredDuplicates, Proven),
        new(ExplainedAccess, Usual),
        new(Contact, Usual),
        new(Terms, Usual),
    ],
    [BrokenReference, ClearHttp, UnlessWhole(DescribedOperations), UnlessHalf(ConformingExamples)]);

    /// <summary>
    /// What each version added, the first one first. Until the grid is frozen a criterion may change; the versions that can no
    /// longer be replayed are then told by <see cref="Replays"/>.
    /// </summary>
    private static readonly IReadOnlyList<IReadOnlyList<string>> Added =
    [
        [BrokenReference.Limit.Reason, .. Codes(PermittedValues, DescribedFields, DescribedOperations, ConformingExamples, UniqueIdentifiers, Presentation)],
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

    private static readonly IReadOnlyList<Criterion> All = [.. Agents.Criteria.Concat(Humans.Criteria).Select(counted => counted.Criterion).Distinct()];

    /// <summary>The criteria of the grid in force, by their code.</summary>
    internal static readonly IReadOnlyDictionary<string, CriterionFamily> Families = All.ToDictionary(criterion => criterion.Name.Code, criterion => criterion.Name.Family);

    /// <summary>The score of this contract, for the agents and for the humans.</summary>
    public static ContractScore Score(ContractToScore contract) => Appraise(contract).Score;

    /// <summary>
    /// The score of this contract, and what to do to improve it: each criterion that finds something lacking, with the points it
    /// brings alone, the ones that bring the most first and, for as many points, those with the fewest places to correct. A
    /// criterion with nothing to judge is left out.
    /// </summary>
    public static ContractAppraisal Appraise(ContractToScore contract) => Appraise(contract, Version);

    /// <summary>Whether a contract gets from this version the points it had then: not from the two that gave a bonus.</summary>
    internal static bool Replays(int version) => version is not (3 or 4);

    /// <summary>The same, by this version of the grid.</summary>
    internal static ContractAppraisal Appraise(ContractToScore contract, int version)
    {
        var release = new GridRelease(Added.Take(version).SelectMany(codes => codes).ToHashSet(StringComparer.Ordinal));
        var judged = new JudgedContract(All.ToDictionary(criterion => criterion.Name.Code, criterion => criterion.Judge(contract.Declared)), contract.HasBrokenReference);
        var score = new ContractScore(Agents.Score(judged, release), Humans.Score(judged, release));
        return new ContractAppraisal(score,
        [
            .. from criterion in All
               where release.Holds(criterion.Name.Code)
               let judgement = judged.On(criterion)
               where judgement.LacksSomething()
               let gain = new PointsToGain(score.Agents.LeftOn(criterion.Name.Code), score.Humans.LeftOn(criterion.Name.Code))
               let places = LackingPlaces.Of(judgement.Unmet)
               orderby gain.Total() descending, places.Count
               select new Improvement(new Lack(criterion.Name.Code, places), gain),
        ]);
    }

    /// <summary>The family of the criterion of this code; none for a code the grid in force does not hold.</summary>
    public static CriterionFamily? FamilyOf(string code) => Families.TryGetValue(code, out var family) ? family : null;

    private static IEnumerable<string> Codes(params Criterion[] criteria) => criteria.Select(criterion => criterion.Name.Code);

    private static Criterion Understand(string code, Func<DeclaredContract, Judgement> judge) => new(new(code, CriterionFamily.Understand), judge);

    private static Criterion Call(string code, Func<CallableOperations, Judgement> judge) => new(new(code, CriterionFamily.Call), contract => judge(contract.Use.Calls.Operations));

    private static Criterion Recover(string code, Func<CallableOperations, Judgement> judge) => new(new(code, CriterionFamily.Recover), contract => judge(contract.Use.Calls.Operations));

    private static Criterion Secure(string code, Func<CallableOperations, Judgement> judge) => new(new(code, CriterionFamily.Secure), contract => judge(contract.Use.Calls.Operations));

    /// <summary>The best level asks this criterion of every subject the contract holds.</summary>
    private static GridLimit UnlessWhole(Criterion criterion) =>
        new(new(criterion.Name.Code, ReadinessLevel.Ready), contract => !contract.On(criterion).Share.IsWhole());

    /// <summary>The best level asks this criterion of half of the subjects the contract holds.</summary>
    private static GridLimit UnlessHalf(Criterion criterion) =>
        new(new(criterion.Name.Code, ReadinessLevel.Ready), contract => !contract.On(criterion).Share.IsHalf());
}
