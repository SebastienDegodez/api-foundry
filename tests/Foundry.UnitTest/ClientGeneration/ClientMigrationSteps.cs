// Bindings of client-migration.feature: the calls of the consumer's .NET code a new version of an API touches (FR-505), at the
// use-case level. ListTouchedCallsUseCase reads the pinned Kiota (the real PinnedKiota), the Kiota installed (a double), the
// lock through the real adapter over a temporary copy of the reference repository checkout
// (tests/Resources/reference/client-migration), and what the portal compared, doubled. The compiler is doubled too: each
// refusal it gives is checked against the line of the reference repository it names, and each edit a guide makes is made to
// that very line. The real Kiota and the real compiler on
// that same repository are proven by Foundry.IntegrationTest (Cli/MigrateTests, Cli/MigrateFixesTests).
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Reqnroll;

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "client-migration")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ClientMigrationSteps : IDisposable
{
    private static readonly string Repositories = Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "client-migration");
    private static readonly string Reference = Path.Combine(Repositories, "checkout");

    /// <summary>What Kiota names of each change, as its real code does (MigrateTests).</summary>
    private static readonly Dictionary<string, ClientSymbol> Symbols = new()
    {
        ["body/status"] = new("Order_status", "PENDING"),
        ["body/customerId"] = new("OrderRequest", "CustomerId"),
        ["body/coupon"] = new("OrderRequest", "Coupon"),
    };

    private static readonly Dictionary<string, MissingFix> Reasons = new()
    {
        ["aucun guide de migration publié"] = MissingFix.NoPublishedGuide,
        ["transformation du guide inapplicable"] = MissingFix.GuideNotApplicable,
        ["transformation du guide inapplicable (rien à cet endroit ne porte le nom du champ à ajouter)"] = MissingFix.NoValueOfItsName,
        ["fichier que Foundry ne modifie pas"] = MissingFix.FileNotChangeable,
    };

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-");
    private readonly InstalledKiota installed = new() { Version = Pinned() };
    private readonly List<ClassifiedChange> changes = [];
    private readonly List<MigrationComparison> others = [];
    private readonly Dictionary<ClassifiedChange, GuideCalls> guides = [];
    private readonly Compiler compiler = new();
    private ComparisonStanding standing = ComparisonStanding.Merged;
    private Dictionary<string, string> footprint = [];
    private TouchedCallsViewModel? analysed;
    private Exception? refusal;

    public void Dispose() => repository.Delete(recursive: true);

    [Given(@"^le dépôt checkout tient un client d'acme-orders 2\.4\.1 pour orders\.get et orders\.create, écrit par la version de Kiota épinglée$")]
    public void TheRepositoryHoldsAClient()
    {
        Holds("checkout");
        WriteLock(Pinned().Value);
    }

    [Given(@"^Karim travaille dans le dépôt ledger-tools, sans client d'acme-orders ni verrou de Kiota$")]
    public void ARepositoryWithoutAnyClient() => Holds("ledger-tools");

    [Given(@"^Karim travaille dans un dépôt checkout dont le verrou de Kiota ne fixe qu'acme-payments 2\.3\.0$")]
    public void ARepositoryWithTheClientOfAnotherApi() => Holds("checkout-payments");

    [Given(@"^le client d'acme-orders du dépôt checkout est généré en (\w+)$")]
    public void AClientInThisLanguage(string language) => WriteLock(Pinned().Value, language);

    [Given(@"^le dépôt checkout ne tient que le client (Python|Java) d'acme-orders$")]
    public void OnlyTheClientIn(string language) => OnlyTheClientOf("acme-orders", language);

    [Given(@"^le dépôt checkout ne tient que les clients Java et Python d'acme-orders$")]
    public void OnlyTheClientsInJavaAndPython()
    {
        OnlyTheClientIn("Java");
        OnlyTheClientIn("Python");
    }

    [Given(@"^le dépôt checkout tient seulement le client (Python|Java) d'« Acme Orders », qui a le même paquet$")]
    public void OnlyTheClientOfAnotherApiIn(string language) => OnlyTheClientOf("Acme%20Orders", language);

    /// <summary>The client in this language in the folder of its own, its lock naming the contract as Foundry does.</summary>
    private void OnlyTheClientOf(string contract, string language)
    {
        WriteLock(Pinned().Value, language);
        var folder = Path.GetDirectoryName(LockIn(language))!;
        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        Directory.Move(Path.GetDirectoryName(LockPath())!, folder);
        File.WriteAllText(LockIn(language), File.ReadAllText(LockIn(language)).Replace("../AcmeOrders-", "../" + contract + "-", StringComparison.Ordinal));
        Assert.Contains("../" + contract + "-", File.ReadAllText(LockIn(language)), StringComparison.Ordinal);
    }

    [Given(@"^le dépôt checkout tient seulement un verrou (Python|Java) qu'une fusion a laissé en conflit$")]
    public void OnlyALockInConflictIn(string language)
    {
        Directory.Delete(Path.GetDirectoryName(LockPath())!, recursive: true);
        ALockInConflictTooIn(language);
    }

    [Given(@"^le dépôt checkout tient aussi un verrou (Python|Java) qu'une fusion a laissé en conflit$")]
    public void ALockInConflictTooIn(string language)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LockIn(language))!);
        File.WriteAllText(LockIn(language), "<<<<<<< HEAD\n{}\n=======\n{}\n>>>>>>> main\n");
    }

    /// <summary>The lock of the client of acme-orders in this language, in the folder of its own.</summary>
    private string LockIn(string language) =>
        Path.Combine(repository.FullName, language == "Java" ? "src/main/java/generated/acmeorders" : "src/generated/acme_orders", "kiota-lock.json");

    [Given(@"^le portail a comparé acme-orders 2\.4\.1 à la version 3\.0\.0, fusionnée$")]
    public void ThePortalComparedAMergedVersion() => standing = ComparisonStanding.Merged;

    [Given(@"^le portail n'a pas pu classer les changements d'acme-orders 2\.4\.1 à 3\.0\.0$")]
    public void ThePortalCouldNotClassify() => (standing, _) = (ComparisonStanding.Unclassified, changes.RemoveAll(_ => true));

    [Given(@"^le portail a comparé acme-orders 2\.4\.1 à la version ([0-9.]+), seulement proposée$")]
    public void ThePortalComparedAProposedVersion(string version) => others.Add(Comparison(version, ComparisonStanding.Proposed));

    [Given(@"^les changements classés par le portail sont$")]
    public void TheChangesAre(DataTable classified) => changes.AddRange(classified.Rows.Select(row =>
        Change(row["opération"], row["clé"], row["partie"], row["place"], row["genre"], row["valeur"], row["signe"], row["classement"])));

    [Given(@"^le portail classe aussi cassant pour orders\.create, dans la requête, « ([^»]+) » de genre « ([^»]+) », retiré$")]
    public void AnotherChangeOfTheRequest(string place, string kind) =>
        changes.Add(Change("orders.create", "POST /orders", "request", place, kind, string.Empty, "removed", "breaking"));

    [Given(@"^un guide est publié pour chaque changement cassant d'orders\.create$")]
    public void AGuideIsPublishedOfEach() => changes.Where(change => change.Place.Operation.Name == "orders.create").ToList().ForEach(change => guides[change] = new GuideCalls("call()", "call(changed)"));

    [Given(@"^un guide est publié pour chaque changement cassant d'orders\.create, dont « ([^»]+) », retiré$")]
    public void AGuideIsPublishedOfEachAndOf(string place)
    {
        AnotherChangeOfTheRequest(place, "property");
        compiler.After.Add(new CompilerFinding(Line("src/Api.cs:140"), new CompilerWords("'OrderRequest' does not contain a definition for 'Coupon'", "Coupon")));
        AGuideIsPublishedOfEach();
    }

    [Given(@"^le guide publié de « ([^»]+) » montre le même appel avant et après$")]
    public void AGuideThatChangesNothing(string place) => guides[ChangeAt(place)] = new GuideCalls("call()", "call()");

    [Given(@"^les guides s'appliquent à ces appels$")]
    public void TheGuidesApply(DataTable applied) => compiler.Found.AddRange(applied.Rows.Select(row =>
        new FoundEdit(new EditedCall(Line(row["ligne"]), ChangeAt(row["changement"])), new CodeEdit(After(row["ligne"], row["après"]), row["devient"]))));

    [Given(@"^le guide de « ([^»]+) » retire « ([^»]+) » de la ligne « ([^»]+) »$")]
    public void TheGuideRemoves(string place, string text, string line)
    {
        var end = After(line, text).End;
        compiler.Found.Add(new FoundEdit(new EditedCall(Line(line), ChangeAt(place)), new CodeEdit(new CodeSpan(end - text.Length, end + 1), string.Empty)));
    }

    [Given(@"^rien, à la ligne « ([^»]+) », ne porte le nom de « ([^»]+) »$")]
    public void NothingHasTheName(string line, string place) => compiler.WithoutValue.Add(new EditedCall(Line(line), ChangeAt(place)));

    [Given(@"^avec ces correctifs, le compilateur refuse « ([^»]+) »$")]
    public void TheCompilerRefusesTheFix(string line) => compiler.Fixed.Add(new CompilerFinding(Line(line), new CompilerWords("Cannot convert", "customerId")));

    [Given(@"^« ([^»]+) » est un fichier que Foundry ne modifie pas$")]
    public void AFileFoundryDoesNotChange(string file) => compiler.Unchangeable = file;

    [Given(@"^le compilateur refuse(?: aussi,)? contre la version 3\.0\.0$")]
    public void TheCompilerRefusesTheTarget(DataTable refused) => compiler.After.AddRange(Findings(refused));

    [Given(@"^le compilateur refuse déjà, contre le client actuel$")]
    public void TheCompilerRefusesTheClient(DataTable refused) => compiler.Before.AddRange(Findings(refused));

    [Given(@"^le compilateur ne refuse rien contre la version 3\.0\.0$")]
    public void TheCompilerRefusesNothing() => compiler.After.Clear();

    [Given(@"^le compilateur n'a pas lu jusqu'au bout « ([^»]+) »$")]
    public void TheCompilerDidNotRead(string project) => compiler.Unread.Add(UnreadPlace.Whole(new RepositoryPath(project)));

    [Given(@"^le compilateur n'a pas lu « ([^»]+) » pour « ([^»]+) »$")]
    public void TheCompilerDidNotReadAFramework(string project, string framework) => compiler.Unread.Add(new UnreadPlace(new RepositoryPath(project), framework));

    [Given(@"^le client du dépôt checkout a été écrit par Kiota ([0-9.]+)$")]
    public void AnotherKiotaWroteTheClient(string version) => WriteLock(version);

    [Given(@"^Kiota ([0-9.]+) est installé sur le poste de Karim$")]
    public void AnotherKiotaIsInstalled(string version) => installed.Version = GeneratorVersion.Of(version);

    [When(@"^Karim analyse la migration d'« ([^»]+) » vers « ([^»]+) »$")]
    public async Task Analyses(string api, string version)
    {
        footprint = Footprint();
        var useCase = new ListTouchedCallsUseCase(new PinnedKiota(), installed, new KiotaLockFiles(repository.FullName),
            new Portal([Comparison("3.0.0", standing), .. others]), compiler);
        try
        {
            analysed = await useCase.HandleAsync(new ListTouchedCallsQuery(new ApiName(api), new ApiVersion(version)), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    [Then(@"^les appels touchés sont$")]
    public void TheTouchedCallsAre(DataTable expected) => Assert.Equal(
        expected.Rows.Select(row => (row["ligne"], row["changement"])),
        Analysed().Calls.Select(call => (Written(call.Line), Written(Assert.Single(call.Changes)))));

    [Then(@"^le correctif de « ([^»]+) » remplace « ([^»]+) » par « ([^»]+) »$")]
    public void TheFixReplaces(string line, string before, string after)
    {
        var lines = Fix(line).Lines!;
        var read = Assert.Single(lines.Before);
        Assert.Equal((LineOf(line), Assert.Single(lines.After)), (read, read.Replace(before, after, StringComparison.Ordinal)));
        Assert.Contains(before, read, StringComparison.Ordinal);
    }

    [Then(@"^(\d+) correctifs? (?:est|sont) proposés?$")]
    public void TheNumberOfFixesIs(int count) => Assert.Equal(count, Analysed().Fixes.Count(fix => fix.Lines is not null));

    [Then(@"^« ([^»]+) » est sans correctif : (.+)$")]
    public void TheCallHasNoFix(string line, string reason) => Assert.Equal((Reasons[reason], null), (Fix(line).Missing, Fix(line).Lines));

    [Then(@"^(\d+) appels touchés sont annoncés$")]
    public void TheNumberOfTouchedCallsIs(int count) => Assert.Equal(count, Analysed().Calls.Count);

    [Then(@"^chaque fichier du dépôt est identique à l'octet près, et aucun n'est ajouté$")]
    public void TheRepositoryIsUnchanged() => Assert.Equal(footprint, Footprint());

    [Then(@"^ni « ([^»]+) » ni « ([^»]+) » n'apparaissent, à aucun titre$")]
    public void NeitherAppears(string field, string operation) => Assert.DoesNotContain(
        Analysed().ToCheck.Concat(Analysed().Calls.SelectMany(call => call.Changes)).Select(Written),
        change => change.Contains(field, StringComparison.Ordinal) || change.Contains(operation, StringComparison.Ordinal));

    [Then(@"^le compilateur ne cherche que les changements cassants d'orders\.get et d'orders\.create$")]
    public void OnlyTheBreakingChangesUsedAreLookedFor() => Assert.Equal(["orders.get", "orders.create"], compiler.Asked!.Select(change => change.Place.Operation.Name));

    [Then(@"^l'appel « ([^»]+) » est touché par (\d+) changements$")]
    public void TheCallIsTouchedBy(string line, int count) => Assert.Equal(count, Assert.Single(Analysed().Calls, call => Written(call.Line) == line).Changes.Count);

    [Then(@"^(\d+) ligne qui ne compilait déjà pas est annoncée à part$")]
    public void AlreadyFailing(int count) => Assert.Equal((count, 0), (Analysed().AlreadyFailing, Analysed().Unexplained.Count));

    [Then(@"^la ligne « ([^»]+) » est dite à part, sans changement cassant qui l'explique$")]
    public void TheLineIsUnexplained(string line) => Assert.Equal(line, Written(Assert.Single(Analysed().Unexplained).Line));

    [Then(@"^« ([^»]+) » est à vérifier à la main$")]
    public void ToCheck(string place) => Assert.Equal(place, string.Join('/', Assert.Single(Analysed().ToCheck).Place.Part.Location));

    [Then(@"^« ([^»]+) » est annoncé comme non lu$")]
    public void Unread(string project) => Assert.Equal(new UnreadPlace(new RepositoryPath(project), string.Empty), Assert.Single(Analysed().Unread));

    [Then(@"^« ([^»]+) » est annoncé comme non lu pour « ([^»]+) »$")]
    public void UnreadFramework(string project, string framework) => Assert.Equal(new UnreadPlace(new RepositoryPath(project), framework), Assert.Single(Analysed().Unread));

    [Then(@"^l'analyse est refusée : « ([^»]+) »$")]
    public void Refused(string reason) => Assert.Equal((reason, null), (refusal?.Message, analysed));

    [Then(@"^l'analyse est refusée : aucun code \.NET n'est généré pour « ([^»]+) »$")]
    public void NoDotNetCodeGenerated(string api) => RefusedWithout(api, null);

    [Then(@"^l'analyse est refusée : aucun code \.NET n'est généré pour « ([^»]+) », le client trouvé est en (\w+)$")]
    public void NoDotNetCodeButAnotherLanguage(string api, string language) => RefusedWithout(api, language);

    [Then(@"^l'analyse est refusée : aucun code \.NET n'est généré pour « ([^»]+) », le client trouvé dans « ([^»]+) » est en (\w+)$")]
    public void NoDotNetCodeButAnotherLanguageElsewhere(string api, string folder, string language) => RefusedWithout(api, language, folder);

    [Then(@"^ni Kiota ni le compilateur ne sont sollicités$")]
    public void NeitherKiotaNorTheCompilerIsAsked() => Assert.Equal((0, null), (installed.Asked, compiler.Asked));

    [Then(@"^rien n'est compilé$")]
    public void NothingIsCompiled() => Assert.Null(compiler.Asked);

    private void RefusedWithout(string api, string? found, string folder = "src/Generated/AcmeOrders")
    {
        var absent = Assert.IsType<ClientNotGeneratedException>(refusal);
        Assert.Equal((api, folder, found), (absent.Api.Value, absent.Folder, absent.Found?.Value));
        Assert.Equal(folder != "src/Generated/AcmeOrders", absent.FoundApart);
        Assert.Null(analysed);
    }

    private CallFixViewModel Fix(string line) => Assert.Single(Analysed().Fixes, fix => Written(fix.Call.Line) == line);

    private ClassifiedChange ChangeAt(string place) => changes.Single(change => string.Join('/', change.Place.Part.Location) == place);

    private static SourceLine Line(string line) => new(new RepositoryPath(line.Split(':')[0]), int.Parse(line.Split(':')[1], System.Globalization.CultureInfo.InvariantCulture));

    private static string LineOf(string line) => File.ReadLines(Path.Combine(Reference, Line(line).File.Value)).ElementAt(Line(line).Number - 1);

    /// <summary>The place just after these words of a line of the reference repository, in its file.</summary>
    private static CodeSpan After(string line, string words)
    {
        var text = File.ReadAllText(Path.Combine(Reference, Line(line).File.Value));
        var start = text.Split('\n').Take(Line(line).Number - 1).Sum(before => before.Length + 1);
        var end = text.IndexOf(words, start, StringComparison.Ordinal) + words.Length;
        Assert.Contains(words, LineOf(line), StringComparison.Ordinal);
        return new CodeSpan(end, end);
    }

    private TouchedCallsViewModel Analysed() => analysed ?? throw new InvalidOperationException("not analysed: " + refusal);

    private static GeneratorVersion Pinned() => new PinnedKiota().Generator().Version;

    private static string Written(SourceLine line) => line.File.Value + ":" + line.Number;

    private static string Written(ClassifiedChange change) =>
        $"{change.Place.Operation.Name} {change.Place.Part.Part} {string.Join('/', change.Place.Part.Location)} {change.What.Fact.Kind} {change.What.Fact.Value}".TrimEnd();

    private static ClassifiedChange Change(string operation, string key, string part, string place, string kind, string value, string sign, string verdict) =>
        new(new ChangedPlace(new MigratedOperation(operation, OperationAddress.Of(key)), new ChangedPart(part, place.Split('/').ToValueList())),
            new ClassifiedFact(new ChangedFact(kind, value), new ChangeRuling(sign, verdict)));

    private MigrationComparison Comparison(string version, ComparisonStanding found) =>
        new(new ClientMigration(ApiIdentity.Of("acme-orders", "2.4.1"), new ApiVersion(version)), new ComparisonReading(found, new ClassifiedChanges(changes, new PublishedGuides(guides))));

    /// <summary>The refusals of the table, each at a line of the reference repository; what the reference holds is checked for the lines of the story.</summary>
    private static IEnumerable<CompilerFinding> Findings(DataTable refused) => refused.Rows.Select(row =>
    {
        var (file, number) = (row["ligne"].Split(':')[0], int.Parse(row["ligne"].Split(':')[1], System.Globalization.CultureInfo.InvariantCulture));
        if (row["code"] is "OrderRequest" || file.EndsWith("OrderView.cs", StringComparison.Ordinal))
        {
            Assert.Contains(row["code"], File.ReadLines(Path.Combine(Reference, file)).ElementAt(number - 1), StringComparison.Ordinal);
        }
        return new CompilerFinding(new SourceLine(new RepositoryPath(file), number), new CompilerWords(row["message"], row["code"]));
    });

    private Dictionary<string, string> Footprint() => Directory.EnumerateFiles(repository.FullName, "*", SearchOption.AllDirectories)
        .ToDictionary(file => Path.GetRelativePath(repository.FullName, file), file => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))));

    private string LockPath() => Path.Combine(repository.FullName, "src", "Generated", "AcmeOrders", "kiota-lock.json");

    /// <summary>The repository holds this one of the reference, and nothing else.</summary>
    private void Holds(string name)
    {
        repository.Delete(recursive: true);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(Repositories, name), "*", SearchOption.AllDirectories))
        {
            var copy = Path.Combine(repository.FullName, Path.GetRelativePath(Path.Combine(Repositories, name), file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    private void WriteLock(string kiota, string language = "CSharp")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LockPath())!);
        File.WriteAllText(LockPath(), $$"""
            {
              "descriptionLocation": "../AcmeOrders-2.4.1.openapi.yaml",
              "kiotaVersion": "{{kiota}}",
              "language": "{{language}}",
              "includePatterns": ["/orders/{orderId}#GET", "/orders#POST"],
              "excludePatterns": []
            }
            """);
    }

    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public GeneratorVersion? Version { get; set; }

        public int Asked { get; private set; }

        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken)
        {
            Asked++;
            return Task.FromResult(Version);
        }
    }

    private sealed class Portal(IReadOnlyList<MigrationComparison> comparisons) : IClientMigrationSources
    {
        public Task<MigrationComparisons> ComparisonsOfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(new MigrationComparisons(comparisons));

        public Task<ServedClientContract> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult(new ServedClientContract(api, "openapi: 3.0.3", new ClientOperations([])));
    }

    /// <summary>The compiler: what it refuses in each compilation, the last one with the fixes; what each change touches of the client, and what its guide makes of the calls.</summary>
    private sealed class Compiler : IConsumerCompilationsGateway
    {
        public List<CompilerFinding> Before { get; } = [];

        public List<CompilerFinding> After { get; } = [];

        public List<CompilerFinding> Fixed { get; } = [];

        public List<FoundEdit> Found { get; } = [];

        public List<EditedCall> WithoutValue { get; } = [];

        public string? Unchangeable { get; set; }

        public List<UnreadPlace> Unread { get; } = [];

        public ClassifiedChanges? Asked { get; private set; }

        public Task<MigrationAnalysis> CompileAsync(ApiClientPlanViewModel plan, ClassifiedChanges breaking, CancellationToken cancellationToken)
        {
            Assert.Equal(("acme-orders", "3.0.0", "src/Generated/AcmeOrders"), (plan.Api.Name.Value, plan.Api.Version.Value, plan.Folder));
            Assert.Equal(["/orders/{orderId}#GET", "/orders#POST"], plan.IncludePaths);
            Asked = breaking;
            var compiled = new MigrationCompilation(
                new CompilerRuns(new CompilerRun(Before.ToValueList(), ValueList()), new CompilerRun(After.ToValueList(), Unread.ToValueList())),
                new ChangeTraces(breaking.Select(change => new ChangeTrace(change, SymbolsOf(change)))));
            var calls = compiled.TouchedCalls();
            var files = calls.Select(call => call.Line.File).Distinct().Where(file => file.Value != Unchangeable)
                .Select(file => new SourceFile(file, File.ReadAllText(Path.Combine(Reference, file.Value))));
            var fixes = CallFixes.Of(calls, breaking.Guides, new FoundEdits(Found, new MissingFixes(WithoutValue, MissingFix.GuideNotApplicable)), new SourceFiles(files));
            return Task.FromResult(new MigrationAnalysis(compiled, fixes.Accepted(compiled.Runs, CompilerWarnings.None, new CompilerRun(Fixed.ToValueList(), Unread.ToValueList()))));
        }

        private static ValueList<UnreadPlace> ValueList() => new([]);

        private static ValueList<ClientSymbol> SymbolsOf(ClassifiedChange change) =>
            Symbols.TryGetValue(string.Join('/', change.Place.Part.Location), out var symbol) ? [symbol] : [];
    }
}
