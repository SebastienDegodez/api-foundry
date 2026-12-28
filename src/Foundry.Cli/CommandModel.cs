using System.CommandLine;

namespace Foundry.Cli;

/// <summary>What an option takes: nothing (a flag, which accepts <c>=true</c> or <c>=false</c>), a text, or a whole number.</summary>
internal enum OptionKind
{
    Flag,
    Text,
    Number,
}

/// <summary>
/// An option of a command: its names (the one a message names it by first, then its aliases), the parameter label the usage
/// writes after it, the key of its words in the message file and what it takes.
/// </summary>
internal sealed class OptionModel
{
    public OptionModel(string[] names, string? parameter, string descriptionKey, OptionKind kind, bool required, string[]? choices = null, bool repeatable = false)
    {
        Choices = choices;
        Repeatable = repeatable;
        Names = names;
        Parameter = parameter;
        DescriptionKey = descriptionKey;
        Kind = kind;
        Required = required;
        Declared = kind == OptionKind.Flag
            ? new Option<bool>(names[0], names[1..]) { Arity = ArgumentArity.Zero }
            : new Option<string>(names[0], names[1..]);
    }

    public string[] Names { get; }

    /// <summary>The name a message names the option by: the longest alias.</summary>
    public string Name => Names[0];

    public string? Parameter { get; }

    public string DescriptionKey { get; }

    public OptionKind Kind { get; }

    public bool Required { get; }

    /// <summary>The only values the option takes, compared without regard to case; none when it takes any text.</summary>
    public string[]? Choices { get; }

    /// <summary>Whether the flag answers on its own, as the help does: the command's required options are then not asked for.</summary>
    public bool Alone { get; init; }

    /// <summary>Whether the flag allows what is refused without it: an empty value (<c>--allow-write=$ALLOW</c>, the variable not set) is then refused, where picocli reads it as true.</summary>
    public bool Allows { get; init; }

    /// <summary>Whether the option says by itself what the parameters of the command name (<c>--contract</c>, the API): they are then not asked for.</summary>
    public bool NamesParameters { get; init; }

    /// <summary>Whether the option may be given several times, each time one more value.</summary>
    public bool Repeatable { get; }

    /// <summary>The option as System.CommandLine knows it.</summary>
    public Option Declared { get; }

    /// <summary>The option as the usage help writes it.</summary>
    public OptionHelp Help(Func<string, string> words) =>
        new([.. Names.OrderBy(name => name.Length)], Parameter, words(DescriptionKey), Required);
}

/// <summary>A parameter a command takes after its name: its label in the usage, the key of its words in the message file, and whether the command needs it.</summary>
internal sealed record ParameterModel(string Label, string DescriptionKey, bool Required = true)
{
    /// <summary>The label as the usage writes it: between brackets when the command does without it.</summary>
    public string Shown => Required ? Label : "[" + Label + "]";
}

/// <summary>A command of the command line: its place in the tree, its options and its subcommands, which System.CommandLine routes and <see cref="UsageHelp"/> lays out.</summary>
internal sealed class CommandNode
{
    private readonly List<CommandNode> children = [];

    public CommandNode(string name, CommandNode? parent, string descriptionKey, Command declared, IEnumerable<OptionModel> options)
    {
        Name = name;
        Parent = parent;
        DescriptionKey = descriptionKey;
        Declared = declared;
        Help = Flag("--help", "-h");
        Version = Flag("--version", "-V");
        Options = [Help, Version, .. options];
        Options.ForEach(option => declared.Options.Add(option.Declared));
        parent?.children.Add(this);
        parent?.Declared.Subcommands.Add(declared);
    }

    public string Name { get; }

    public CommandNode? Parent { get; }

    public string DescriptionKey { get; }

    public Command Declared { get; }

    public OptionModel Help { get; }

    public OptionModel Version { get; }

    public List<OptionModel> Options { get; }

    public IReadOnlyList<CommandNode> Children => children;

    /// <summary>The parameters the command takes after its name (<c>&lt;api&gt;</c>), in order, those it needs first; none for most commands.</summary>
    public List<ParameterModel> Parameters { get; } = [];

    /// <summary>
    /// What the command takes after its parameters: values and named fields only a contract knows, which the command reads
    /// itself (<c>foundry call</c>); none for the other commands.
    /// </summary>
    public ParameterModel? ContractArguments { get; private set; }

    /// <summary>The exit code of a command line this command does not accept.</summary>
    public int UsageExitCode { get; private set; } = ExitCode.Usage;

    /// <summary>Declares one more required parameter, to System.CommandLine as well.</summary>
    public CommandNode WithParameter(string label, string key)
    {
        Parameters.Add(new ParameterModel(label, key));
        Declared.Arguments.Add(new Argument<string>(label));
        return this;
    }

    /// <summary>Declares one more parameter the command does without, to System.CommandLine as well.</summary>
    public CommandNode WithOptionalParameter(string label, string key)
    {
        Parameters.Add(new ParameterModel(label, key, Required: false));
        Declared.Arguments.Add(new Argument<string>(label) { Arity = ArgumentArity.ZeroOrOne });
        return this;
    }

    /// <summary>Declares that the command takes the arguments of a contract after its parameters, and the exit code of a command line it refuses.</summary>
    public CommandNode WithContractArguments(string label, string key, int usageExitCode)
    {
        ContractArguments = new ParameterModel(label, key);
        UsageExitCode = usageExitCode;
        Declared.TreatUnmatchedTokensAsErrors = false;
        return this;
    }

    /// <summary>The usage path: <c>foundry review list</c>.</summary>
    public string Path => Parent is null ? Name : Parent.Path + " " + Name;

    /// <summary>The subcommand of this name, none when the command has no such one.</summary>
    public CommandNode? Child(string name) => children.FirstOrDefault(child => child.Name == name);

    /// <summary>The option of this name or alias.</summary>
    public OptionModel? Option(string name) => Options.FirstOrDefault(option => option.Names.Contains(name));

    internal static OptionModel Flag(string name, string alias) => new([name, alias], null, string.Empty, OptionKind.Flag, false);
}

/// <summary>
/// The commands and options System.CommandLine reads: <c>foundry</c> and its commands (<c>generate</c>, <c>audit</c>, <c>score</c>, <c>review</c> and its
/// own, <c>traffic</c>, <c>divergences</c>, <c>workflows</c>, <c>correction</c>, <c>pr</c>, <c>client</c>, <c>apis</c>, <c>call</c>, <c>agent-doc</c>, <c>migrate</c>). Their words are laid out by
/// <see cref="UsageHelp"/>, never by System.CommandLine.
/// </summary>
internal sealed class CommandModel
{
    private const string Instance = "<url>";
    private const string FileParameter = "<file>";

    /// <summary>The option a write outside the mock needs (FR-506), which the list of the operations names too.</summary>
    public const string AllowWrite = "--allow-write";

    /// <summary>The option that describes an operation instead of calling it (P5.3).</summary>
    public const string Schema = "--schema";

    public CommandModel()
    {
        var root = new RootCommand("foundry");
        // Foundry lays out its own help, version and errors: none of the defaults.
        root.Options.Clear();
        root.Directives.Clear();
        Root = new CommandNode("foundry", null, "usage.description", root, []);

        Contract = Text(["--contract"], "<source>", "option.contract", required: true);
        Sarif = Text(["--sarif"], FileParameter, "option.sarif");
        MicrocksUrl = Text(["--microcks-url"], Instance, "option.microcks-url");
        MicrocksClientId = Text(["--microcks-client-id"], "<id>", "option.microcks-client-id");
        MicrocksClientSecretFile = Text(["--microcks-client-secret-file"], FileParameter, "option.microcks-client-secret-file");
        MicrocksTokenUrl = Text(["--microcks-token-url"], Instance, "option.microcks-token-url");
        AuditTeamSpace = Text(["--team-space"], "<folder>", "option.audit-team-space");
        AuditLanguage = Text(["--language", "--lang"], "fr|en", "option.language");

        Proposal = Text(["--proposal"], "<id>", "option.proposal", required: true);
        FoundryUrl = Text(["--foundry-url"], Instance, "option.foundry-url");
        TeamSpaceId = Text(["--team-space-id"], "<id>", "option.team-space-id");
        Language = Text(["--language", "--lang"], "fr|en", "option.review-language");
        OptionModel[] instance = [FoundryUrl, TeamSpaceId, Language];
        OptionModel[] review = [Proposal, .. instance];

        Item = new OptionModel(["--item"], "<number>", "option.item", OptionKind.Number, true);
        Path = Text(["--path"], "<path>", "option.path", required: true);
        Value = Text(["--value"], "<json>", "option.value", required: true);
        Reason = Text(["--reason"], "<text>", "option.reason", required: true);
        Output = Text(["--output"], FileParameter, "option.output");
        Title = Text(["--title"], "<text>", "option.title");
        BodyFile = Text(["--body-file"], FileParameter, "option.body-file");
        OutputDirectory = Text(["--output-directory"], "<directory>", "option.output-directory");
        Out = new OptionModel(["--out"], "files|zip", "option.out", OptionKind.Text, false, choices: ["files", "zip"]);
        TeamSpace = Text(["--team-space"], "<folder>", "option.team-space");
        Technique = new OptionModel(["--technique"], "<code>", "option.technique", OptionKind.Text, false, repeatable: true);
        MergeInto = Text(["--merge-into"], FileParameter, "option.merge-into");
        ReportJson = Text(["--report-json"], FileParameter, "option.report-json");
        ReportSchema = new OptionModel(["--report-schema"], null, "option.report-schema", OptionKind.Flag, false) { Alone = true };
        ReviewPageUrl = Text(["--review-page-url"], Instance, "option.review-page-url");
        Generate = Add("generate", Root, "usage.description", [Contract, Out, OutputDirectory, MergeInto, ReportJson, ReportSchema, TeamSpace, Technique, AuditLanguage, ReviewPageUrl, MicrocksClientId, MicrocksClientSecretFile, MicrocksTokenUrl, MicrocksUrl]);
        Review = Add("review", Root, "foundry.review.usage.description", []);
        List = Add("list", Review, "foundry.review.list.usage.description", review);
        Accept = Add("accept", Review, "foundry.review.accept.usage.description", [.. review, Item]);
        Correct = Add("correct", Review, "foundry.review.correct.usage.description", [.. review, Item, Path, Value]);
        Reject = Add("reject", Review, "foundry.review.reject.usage.description", [.. review, Item, Reason]);
        Approve = Add("approve", Review, "foundry.review.approve.usage.description", review);
        Download = Add("download", Review, "foundry.review.download.usage.description", [.. review, Output]);
        Describe = Add("describe", Review, "foundry.review.describe.usage.description", [.. review, Title, BodyFile]);
        Preview = Add("preview", Review, "foundry.review.preview.usage.description", review);
        Audit = Add("audit", Root, "usage.description", [Contract, AuditTeamSpace, AuditLanguage, MicrocksClientId, MicrocksClientSecretFile, MicrocksTokenUrl, MicrocksUrl, Sarif]);

        // #1007: the points of a contract before its import, without an instance.
        ScoreLanguage = Text(["--language", "--lang"], "fr|en", "option.language");
        ScoreJson = new OptionModel(["--json"], null, "option.score-json", OptionKind.Flag, false);
        Score = Add("score", Root, "foundry.score.usage.description", [ScoreJson, ScoreLanguage])
            .WithParameter("<contract>", "parameter.contract");

        Har = Text(["--har"], FileParameter, "option.har", required: true);
        Traffic = Add("traffic", Root, "foundry.traffic.usage.description", [Har, .. instance]);
        Api = Text(["--api"], "<name>:<version>", "option.api");
        Divergences = Add("divergences", Root, "foundry.divergences.usage.description", [Api, .. instance]);
        WorkflowContract = Text(["--contract"], FileParameter, "option.workflow-contract", required: true);
        FromTraffic = new OptionModel(["--from-traffic"], null, "option.from-traffic", OptionKind.Flag, false);
        Arazzo = Text(["--arazzo"], FileParameter, "option.arazzo");
        Header = Text(["--header"], "<name>", "option.header");
        Workflows = Add("workflows", Root, "foundry.workflows.usage.description", [WorkflowContract, FromTraffic, Arazzo, Header, OutputDirectory, .. instance]);
        CorrectionContract = Text(["--contract"], "<key>", "option.audited-contract", required: true);
        Open = new OptionModel(["--open"], null, "option.open", OptionKind.Flag, false);
        Correction = Add("correction", Root, "foundry.correction.usage.description", [CorrectionContract, Open, .. instance]);
        Repository = Text(["--repository"], "<name>", "option.repository", required: true);
        Base = Text(["--base"], "<branch>", "option.base");
        Forge = Text(["--forge"], "github|azure-devops", "option.forge");
        PullRequest = Add("pr", Root, "foundry.pr.usage.description", [Proposal, Repository, Base, Forge, .. instance]);
        // EP-004-S02: the typed client of an API, generated by Kiota; --lang names the language of the client, not of the messages.
        ClientLanguage = Text(["--lang"], "<language>", "option.client-lang", required: true);
        Client = Add("client", Root, "foundry.client.usage.description", []);
        // EP-004-S04: the operations to generate, by their operationId, and the move of the lock of Kiota to the contract in force.
        ClientOperations = new OptionModel(["--ops"], "<operations>", "option.client-ops", OptionKind.Text, false, repeatable: true);
        ClientUpdate = new OptionModel(["--update"], null, "option.client-update", OptionKind.Flag, false);
        // FR-401: the client from a contract file, without a Foundry instance; the title of the contract names the API, so that <api> is not asked for.
        ClientContract = new OptionModel(["--contract"], FileParameter, "option.client-contract", OptionKind.Text, false) { NamesParameters = true };
        // EP-007: the code of an SDK repository generated again, by its CI or a person; its manifest names the language, so that --lang is not asked for.
        ClientProject = new OptionModel(["--project"], null, "option.client-project", OptionKind.Flag, false) { Alone = true };
        ClientContractRepository = Text(["--contract-repository"], "<name>", "option.client-contract-repository");
        ClientCommit = Text(["--commit"], "<commit>", "option.client-commit");
        ClientProposed = Text(["--proposed"], "<folder>", "option.client-proposed");
        ClientJson = new OptionModel(["--json"], null, "option.client-json", OptionKind.Flag, false);
        ClientGenerate = Add("generate", Client, "foundry.client.generate.usage.description", [ClientLanguage, ClientOperations, ClientUpdate, ClientContract, ClientProject, ClientContractRepository, ClientCommit, ClientProposed, ClientJson, FoundryUrl, TeamSpaceId])
            .WithParameter("<api>", "parameter.api");
        // FR-501: the APIs of the catalogue the person may see, in one scope.
        MineApis = new OptionModel(["--mine"], null, "option.apis-mine", OptionKind.Flag, false);
        UnownedApis = new OptionModel(["--unowned"], null, "option.apis-unowned", OptionKind.Flag, false);
        AllApis = new OptionModel(["--all"], null, "option.apis-all", OptionKind.Flag, false);
        ApisJson = new OptionModel(["--json"], null, "option.apis-json", OptionKind.Flag, false);
        Apis = Add("apis", Root, "foundry.apis.usage.description", [MineApis, UnownedApis, AllApis, ApisJson, FoundryUrl, TeamSpaceId]);
        // FR-501, FR-502: an operation of any API of the catalogue, called on the mock of its API or on its recette; its arguments are the contract's.
        CallJson = new OptionModel(["--json"], null, "option.call-json", OptionKind.Flag, false);
        // Its values are not choices of the model, whose refusal repeats what was written: CallTargetOption reads them.
        CallTarget = Text(["--target"], CallTargetOption.Mock + "|" + CallTargetOption.Recette, "option.call-target");
        CallAllowWrite = new OptionModel([AllowWrite], null, "option.call-allow-write", OptionKind.Flag, false) { Allows = true };
        // P5.3: what the operation takes and gives, without calling it.
        CallSchema = new OptionModel([Schema], null, "option.call-schema", OptionKind.Flag, false);
        Call = Add("call", Root, "foundry.call.usage.description", [CallJson, CallSchema, CallTarget, CallAllowWrite, FoundryUrl, TeamSpaceId])
            .WithParameter("<api>", "parameter.api")
            .WithOptionalParameter("<operation>", "parameter.operation")
            .WithContractArguments("[<value>...] [--<field> <value>...]", "parameter.contract-arguments", ExitCode.CallUsage);
        // P5.4: the sheets of the operations of an API, for an agent.
        AgentDocDirectory = Text(["--output-directory"], "<directory>", "option.agent-doc-directory");
        AgentDocLanguage = Text(["--language", "--lang"], "fr|en", "option.agent-doc-language");
        AgentDoc = Add("agent-doc", Root, "foundry.agent-doc.usage.description", [AgentDocDirectory, AgentDocLanguage, FoundryUrl, TeamSpaceId])
            .WithParameter("<api>", "parameter.api");
        // FR-505: the calls of the repository a breaking change of a version touches.
        MigrateTo = Text(["--to"], "<version>", "option.migrate-to", required: true);
        MigrateJson = new OptionModel(["--json"], null, "option.migrate-json", OptionKind.Flag, false);
        MigrateApply = new OptionModel(["--apply"], null, "option.migrate-apply", OptionKind.Flag, false);
        Migrate = Add("migrate", Root, "foundry.migrate.usage.description", [MigrateTo, MigrateApply, MigrateJson, FoundryUrl, TeamSpaceId])
            .WithParameter("<api>", "parameter.api");
    }

    public CommandNode Root { get; }

    public CommandNode Generate { get; }

    public CommandNode Audit { get; }

    /// <summary><c>score &lt;contract&gt;</c>: the points of a contract file, before it is imported (#1007).</summary>
    public CommandNode Score { get; }

    /// <summary><c>score</c>: the points as one JSON document.</summary>
    public OptionModel ScoreJson { get; }

    public OptionModel ScoreLanguage { get; }

    public CommandNode Review { get; }

    public CommandNode List { get; }

    public CommandNode Accept { get; }

    public CommandNode Correct { get; }

    public CommandNode Reject { get; }

    public CommandNode Approve { get; }

    public CommandNode Download { get; }

    public CommandNode Describe { get; }

    public CommandNode Preview { get; }

    public CommandNode Traffic { get; }

    public CommandNode Divergences { get; }

    public CommandNode Workflows { get; }

    public CommandNode Correction { get; }

    public CommandNode PullRequest { get; }

    /// <summary><c>client</c>: the typed clients of the APIs (EP-004).</summary>
    public CommandNode Client { get; }

    /// <summary><c>client generate &lt;api&gt; --lang csharp</c>: Kiota writes the typed client of the API in the repository (EP-004-S02).</summary>
    public CommandNode ClientGenerate { get; }

    /// <summary><c>apis --mine</c>, <c>--unowned</c> or <c>--all</c>: the APIs of the catalogue the person may see (FR-501).</summary>
    public CommandNode Apis { get; }

    /// <summary><c>apis</c>: the APIs of the team spaces of the person.</summary>
    public OptionModel MineApis { get; }

    /// <summary><c>apis</c>: the APIs no team owns.</summary>
    public OptionModel UnownedApis { get; }

    /// <summary><c>apis</c>: every API the person may see, as without any of the three.</summary>
    public OptionModel AllApis { get; }

    /// <summary><c>apis</c>: the list as one JSON document.</summary>
    public OptionModel ApisJson { get; }

    /// <summary>
    /// <c>call &lt;api&gt; &lt;operation&gt; …</c>: an operation of the catalogue, called on the mock of its API (FR-501, FR-502);
    /// <c>call &lt;api&gt;</c>: the operations of the API, listed.
    /// </summary>
    public CommandNode Call { get; }

    /// <summary><c>agent-doc &lt;api&gt;</c>: a Markdown sheet per group of operations, for an agent (P5.4).</summary>
    public CommandNode AgentDoc { get; }

    /// <summary><c>agent-doc</c>: where the folder of the API goes.</summary>
    public OptionModel AgentDocDirectory { get; }

    /// <summary><c>agent-doc</c>: the language of the sheets.</summary>
    public OptionModel AgentDocLanguage { get; }

    /// <summary><c>migrate &lt;api&gt; --to &lt;version&gt;</c>: the lines of the repository a breaking change of that version touches (FR-505).</summary>
    public CommandNode Migrate { get; }

    /// <summary><c>migrate</c>: the version aimed at, once merged.</summary>
    public OptionModel MigrateTo { get; }

    /// <summary><c>migrate</c>: write the fixes proposed in the repository.</summary>
    public OptionModel MigrateApply { get; }

    /// <summary><c>migrate</c>: the list as one JSON document.</summary>
    public OptionModel MigrateJson { get; }

    /// <summary><c>client generate</c>: the language of the client, as Kiota names it (<c>csharp</c>).</summary>
    public OptionModel ClientLanguage { get; }

    /// <summary><c>client generate</c>: the operations to generate, by their operationId, separated by commas (EP-004-S04).</summary>
    public OptionModel ClientOperations { get; }

    /// <summary><c>client generate</c>: generate the operations of the lock of Kiota from the contract in force (EP-004-S04).</summary>
    public OptionModel ClientUpdate { get; }

    /// <summary><c>client generate</c>: the file of the contract to generate from, without a Foundry instance.</summary>
    public OptionModel ClientContract { get; }

    /// <summary><c>client generate</c>: the SDK repository it runs in is generated again from the contract Foundry imported (EP-007).</summary>
    public OptionModel ClientProject { get; }

    /// <summary><c>client generate --project</c>: the repository of the contract, with <see cref="ClientCommit"/>; the last one imported without them.</summary>
    public OptionModel ClientContractRepository { get; }

    /// <summary><c>client generate --project</c>: the commit of the contract.</summary>
    public OptionModel ClientCommit { get; }

    /// <summary><c>client generate --project</c>: a folder with the project, the changelog and the manifest of the pull request still open.</summary>
    public OptionModel ClientProposed { get; }

    /// <summary><c>client generate --project</c>: what was done, as one JSON document.</summary>
    public OptionModel ClientJson { get; }

    /// <summary><c>call</c>: the answer, or the list of the operations, as one JSON document (FR-503).</summary>
    public OptionModel CallJson { get; }

    /// <summary><c>call</c>: what the operation takes and gives as one JSON document, without calling it (P5.3).</summary>
    public OptionModel CallSchema { get; }

    public OptionModel CallTarget { get; }

    /// <summary>Allows <c>foundry call</c> to write outside the mock (FR-506).</summary>
    public OptionModel CallAllowWrite { get; }

    public OptionModel Contract { get; }

    public OptionModel Out { get; }

    public OptionModel TeamSpace { get; }

    /// <summary><c>audit</c>: the folder of the team space whose audit rules apply; « foundry v1 » without it.</summary>
    public OptionModel AuditTeamSpace { get; }

    public OptionModel Technique { get; }

    /// <summary><c>generate</c>: the API's examples file the new examples are added to, nothing of it overwritten.</summary>
    public OptionModel MergeInto { get; }

    /// <summary><c>generate</c>: where the report for a machine is written, as JSON.</summary>
    public OptionModel ReportJson { get; }

    /// <summary><c>generate</c>: prints the JSON schema of that report, and nothing else.</summary>
    public OptionModel ReportSchema { get; }

    public OptionModel ReviewPageUrl { get; }

    public OptionModel Sarif { get; }

    public OptionModel AuditLanguage { get; }

    public OptionModel MicrocksUrl { get; }

    public OptionModel MicrocksClientId { get; }

    public OptionModel MicrocksClientSecretFile { get; }

    public OptionModel MicrocksTokenUrl { get; }

    public OptionModel Proposal { get; }

    public OptionModel FoundryUrl { get; }

    public OptionModel TeamSpaceId { get; }

    public OptionModel Language { get; }

    public OptionModel Item { get; }

    public OptionModel Path { get; }

    public OptionModel Value { get; }

    public OptionModel Reason { get; }

    public OptionModel Output { get; }

    public OptionModel Title { get; }

    public OptionModel BodyFile { get; }

    public OptionModel Har { get; }

    public OptionModel Api { get; }

    public OptionModel WorkflowContract { get; }

    public OptionModel FromTraffic { get; }

    public OptionModel Arazzo { get; }

    public OptionModel Header { get; }

    public OptionModel OutputDirectory { get; }

    public OptionModel CorrectionContract { get; }

    public OptionModel Open { get; }

    public OptionModel Repository { get; }

    public OptionModel Base { get; }

    public OptionModel Forge { get; }

    /// <summary>The command at the end of this path of names (<c>review</c>, <c>list</c>); the root for none.</summary>
    public CommandNode? Of(IEnumerable<string> names) =>
        names.Aggregate<string, CommandNode?>(Root, (node, name) => node?.Child(name));

    private static OptionModel Text(string[] names, string parameter, string key, bool required = false) =>
        new(names, parameter, key, OptionKind.Text, required);

    private static CommandNode Add(string name, CommandNode parent, string descriptionKey, IEnumerable<OptionModel> options) =>
        new(name, parent, descriptionKey, new Command(name), options);
}
