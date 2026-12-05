using System.CommandLine;

namespace Foundry.Cli;

/// <summary>The commands and options System.CommandLine reads: <c>foundry</c> and its <c>audit</c> command. Their words are laid out by <see cref="UsageHelp"/>, never by System.CommandLine.</summary>
internal sealed class CommandModel
{
    public CommandModel()
    {
        Root = new RootCommand("foundry");
        // Foundry lays out its own help, version and errors (as the Java command line does): none of the defaults.
        Root.Options.Clear();
        Root.Directives.Clear();
        RootHelp = Flag("--help", "-h");
        RootVersion = Flag("--version", "-V");
        Root.Options.Add(RootHelp);
        Root.Options.Add(RootVersion);
        Audit = new Command("audit");
        AuditHelp = Flag("--help", "-h");
        AuditVersion = Flag("--version", "-V");
        Contract = new Option<string>("--contract");
        Sarif = new Option<string>("--sarif");
        Language = new Option<string>("--language", "--lang");
        MicrocksUrl = new Option<string>("--microcks-url");
        MicrocksClientId = new Option<string>("--microcks-client-id");
        MicrocksClientSecretFile = new Option<string>("--microcks-client-secret-file");
        MicrocksTokenUrl = new Option<string>("--microcks-token-url");
        Valued =
        [
            (Contract, "<source>"),
            (Sarif, "<file>"),
            (Language, "fr|en"),
            (MicrocksUrl, "<url>"),
            (MicrocksClientId, "<id>"),
            (MicrocksClientSecretFile, "<file>"),
            (MicrocksTokenUrl, "<url>"),
        ];
        Audit.Options.Add(AuditHelp);
        Audit.Options.Add(AuditVersion);
        Valued.ToList().ForEach(valued => Audit.Options.Add(valued.Option));
        Root.Subcommands.Add(Audit);
    }

    public RootCommand Root { get; }

    public Option<bool> RootHelp { get; }

    public Option<bool> RootVersion { get; }

    public Command Audit { get; }

    public Option<bool> AuditHelp { get; }

    public Option<bool> AuditVersion { get; }

    public Option<string> Contract { get; }

    public Option<string> Sarif { get; }

    public Option<string> Language { get; }

    public Option<string> MicrocksUrl { get; }

    public Option<string> MicrocksClientId { get; }

    public Option<string> MicrocksClientSecretFile { get; }

    public Option<string> MicrocksTokenUrl { get; }

    /// <summary>The options that take a value, with the parameter label the usage names it by.</summary>
    public IReadOnlyList<(Option<string> Option, string Parameter)> Valued { get; }

    private static Option<bool> Flag(string name, string alias) => new(name, alias) { Arity = ArgumentArity.Zero };
}
