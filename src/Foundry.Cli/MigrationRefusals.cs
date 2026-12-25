using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// What a refusal of <c>foundry migrate</c> is told as (FR-505): the code of its reason, the same in every language, and its
/// message in the language of the person, kept under that code. What is not of a migration is told as a call tells it
/// (<see cref="CallRefusals"/>).
/// </summary>
internal sealed class MigrationRefusals(MessageBundle messages)
{
    public CallRefusalReport Of(Exception refusal) => refusal switch
    {
        ClientGeneratorMissingException { Installed: null } missing => Told("ClientGeneratorMissing", missing.Expected.Value),
        ClientGeneratorMissingException other => Told("ClientGeneratorOtherVersion", other.Expected.Value, other.Installed!.Value),
        ClientGenerationFailedException failed => Told(ClientGenerationFailedException.Reason, failed.ExitCode, failed.Output.Trim()),
        ClientNameUnderivableException underivable => Told("ClientNameUnderivable", underivable.Api.Value),
        ClientLockNotFromFoundryException foreign => Told("ClientLockNotFromFoundry", foreign.Lock),
        ClientLockUnreadableException unreadable => Told(ClientLockUnreadableException.Reason, unreadable.Lock),
        ClientFolderLinkedException linked => Told(ClientFolderLinkedException.Reason, linked.Link),
        ClientNotGeneratedException absent => OfAbsentClient(absent),
        ClientLockOfOtherGeneratorException other => Told(ClientLockOfOtherGeneratorException.Reason, other.Locked.Value, other.Pinned.Value),
        ClientAlreadyAtVersionException same => Told(ClientAlreadyAtVersionException.Reason, same.Api.Name.Value, same.Api.Version.Value),
        MigrationOnlyProposedException proposed => Told(MigrationOnlyProposedException.Reason, proposed.Api.Name.Value, proposed.Api.Version.Value),
        MigrationNotComparedException other => OfMigration(MigrationNotComparedException.Reason, other.Migration),
        MigrationUnclassifiedException unread => OfMigration(MigrationUnclassifiedException.Reason, unread.Migration),
        MigrationNotServedException absent => Told(MigrationNotServedException.Reason, absent.Api.Name.Value, absent.Api.Version.Value),
        MigrationSourceUnreadableException => Told(MigrationSourceUnreadableException.Reason),
        OperationsNotInContractException unknown => Told("OperationsNotInContract", string.Join(", ", unknown.Operations)),
        DotnetMissingException => Told(DotnetMissingException.Reason),
        ConsumerProjectMissingException missing => Told(ConsumerProjectMissingException.Reason, missing.Folder),
        ConsumerBuildFailedException failed => Told(ConsumerBuildFailedException.Reason, failed.Output),
        ConsumerBuildLeavesCopyException leaving => Told(ConsumerBuildLeavesCopyException.Reason, leaving.Project, leaving.Place),
        RepositoryChangedException changed => Told(RepositoryChangedException.Reason, Named(changed.Files)),
        FixesNotWrittenException { Left.Count: 0 } unwritten => Told(FixesNotWrittenException.Reason, Named(unwritten.Files)),
        FixesNotWrittenException left => Told(FixesNotWrittenException.Reason + ".left", Named(left.Files), Named(left.Left)),
        ConsumerNotReadException unread => Told(ConsumerNotReadException.Reason, string.Join(", ", unread.Places.Select(UnreadPlaceReport.Of))),
        _ => Otherwise(refusal),
    };

    private static string Named(IEnumerable<RepositoryPath> files) => string.Join(", ", files.Select(file => file.Value));

    /// <summary>Why, and the command that generates the code; then where it was looked for, or the client in another language found there.</summary>
    private CallRefusalReport OfAbsentClient(ClientNotGeneratedException absent)
    {
        var refused = Told(ClientNotGeneratedException.Reason, absent.Api.Value, ShellWord.Of(absent.Api.Value));
        var found = absent.Found is { } language
            ? messages.Text(ClientNotGeneratedException.Reason + (absent.FoundApart ? ".apart" : ".otherLanguage"), absent.Folder, language.Value)
            : messages.Text(ClientNotGeneratedException.Reason + ".lookedFor", absent.Folder);
        return refused with { Message = refused.Message + "\n" + found };
    }

    private CallRefusalReport OfMigration(string reason, ClientMigration migration) => Told(reason, migration.From.Name.Value, migration.From.Version.Value, migration.To.Value);

    private CallRefusalReport Told(string reason, params object[] parameters) => new(reason, messages.Text(reason, parameters));

    private CallRefusalReport Otherwise(Exception refusal)
    {
        var (_, reason, message) = new CallRefusals(messages, "MigrationFailed").Of(refusal);
        return new CallRefusalReport(reason, message);
    }
}
